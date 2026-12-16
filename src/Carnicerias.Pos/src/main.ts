import {OfflineCoordinator} from "./offline-coordinator";
import {OfflineJournal} from "./offline-journal";
import {createHash} from "node:crypto";
import {configureInstallation} from './activation-wizard';
import { toAsciiUserAgent } from "./http-user-agent";
import { verifyPinnedApiCertificate } from "./api-certificate-policy";
import { sendReceiptCopy } from "./receipt-copy-print";
import { createReceiptCopyHtml } from "./receipt-preview";
import { createReceiptPreviewHtml } from "./receipt-preview";
import path from "node:path";
import { randomBytes, randomUUID } from "node:crypto";
import { mkdirSync, readFileSync } from "node:fs";
import { mkdir, writeFile } from "node:fs/promises";
import { pathToFileURL } from "node:url";
import {
  app,
  BrowserWindow,
  dialog,
  ipcMain,
  net,
  protocol,
  safeStorage,
  session,
  type IpcMainInvokeEvent,
} from "electron";
import {
  resolveAppAsset,
  toBackendRequest,
  toBackendUrl,
} from "./app-protocol";
import { createDiagnostic } from "./diagnostic";
import { parseDeploymentConfig, resolveConfigPath } from "./deployment-config";
import { HasarSerialSession } from "./hasar-serial";
import { printHasarSaleWithLedger } from "./hasar-sale-ledger";
import {
  issueHasarFiscalTicket,
  issueHasarNonFiscalTicket,
} from "./hasar-ticket";
import { NativeChannel } from "./native-api";
import { initialUrlForProfile, resolvePosProfile } from "./pos-profile";
import { validateReceiptRequest } from "./receipt-pdf";
import { sendSerialBytes, sendSerialReceipt } from "./serial-printer";
import { sendEscPosReceipt } from "./escpos-receipt";
import {
  fetchAssignedDevices,
  noDevices,
  TerminalDevices,
  type AssignedDevices,
} from "./terminal-devices";
import {
  createSecureWebPreferences,
  isAllowedNavigation,
} from "./security-policy";
import { loadTerminalCredential } from "./terminal-credential";
import {
  shiftClosingHtml,
  shiftClosingLines,
  validateShiftClosingReport,
} from "./shift-closing-report";

function createContentSecurityPolicy(nonce?: string): string {
  const nonceSource = nonce ? ` 'nonce-${nonce}'` : "";
  return [
    "default-src 'self'",
    "base-uri 'self'",
    "connect-src 'self'",
    "font-src 'self'",
    "frame-ancestors 'none'",
    "img-src 'self' data:",
    "object-src 'none'",
    `script-src 'self'${nonceSource}`,
    `style-src 'self'${nonceSource}`,
  ].join("; ");
}

protocol.registerSchemesAsPrivileged([
  {
    scheme: "app",
    privileges: {
      corsEnabled: true,
      secure: true,
      standard: true,
      supportFetchAPI: true,
    },
  },
]);

const profile = resolvePosProfile(app.isPackaged && !process.argv.some(arg=>arg.startsWith('--pos-profile=')) ? [...process.argv,'--pos-profile=saas-caja'] : process.argv, app.getPath("userData"));
const initialTerminalCredential = process.env.CARNICERIAS_POS_TERMINAL_TOKEN;
delete process.env.CARNICERIAS_POS_TERMINAL_TOKEN;
if (initialTerminalCredential && !profile.name) {
  throw new Error("A named POS profile is required for terminal provisioning");
}
if (profile.name) {
  mkdirSync(profile.userDataPath, { recursive: true });
  app.setPath("userData", profile.userDataPath);
  app.setPath("sessionData", profile.userDataPath);
}

if(!app.requestSingleInstanceLock())app.exit(0);
let starting = true;
app.commandLine.appendSwitch("lang", "es-AR");

function validateIpcSender(event: IpcMainInvokeEvent): void {
  if (!event.senderFrame || !isAllowedNavigation(event.senderFrame.url)) {
    throw new Error("Rejected IPC sender");
  }
}

function registerNativeApi(
  devices: TerminalDevices,
  synchronizeDevices: () => Promise<AssignedDevices>,
): void {
  let receiptPreviewWindow: BrowserWindow | undefined;
  ipcMain.handle(
    NativeChannel.PreviewReceipt,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      const html = await createReceiptPreviewHtml(payload);
      receiptPreviewWindow?.destroy();
      const parent = BrowserWindow.fromWebContents(event.sender) ?? undefined;
      const preview = new BrowserWindow({
        parent,
        width: 940,
        height: 900,
        minWidth: 420,
        minHeight: 400,
        show: false,
        autoHideMenuBar: true,
        title: "Comprobante de compra",
        backgroundColor: "#e5e7eb",
        webPreferences: {
          contextIsolation: true,
          nodeIntegration: false,
          sandbox: true,
          webSecurity: true,
        },
      });
      receiptPreviewWindow = preview;
      preview.once("closed", () => {
        if (receiptPreviewWindow === preview) receiptPreviewWindow = undefined;
      });
      preview.webContents.on("will-navigate", (e) => e.preventDefault());
      preview.webContents.setWindowOpenHandler(() => ({ action: "deny" }));
      try {
        await preview.loadURL(
          "data:text/html;charset=utf-8," + encodeURIComponent(html),
        );
        if (!preview.isDestroyed()) {
          preview.show();
          preview.focus();
        }
      } catch (error) {
        if (!preview.isDestroyed()) preview.destroy();
        throw error;
      }
    },
  );
  ipcMain.handle(
    NativeChannel.PrintReceiptCopy,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      const html = await createReceiptCopyHtml(payload);
      const receiptWindow = new BrowserWindow({
        parent: BrowserWindow.fromWebContents(event.sender) ?? undefined,
        show: false,
        skipTaskbar: true,
        webPreferences: {
          contextIsolation: true,
          nodeIntegration: false,
          sandbox: true,
          webSecurity: true,
        },
      });
      receiptWindow.webContents.on("will-navigate", (e) => e.preventDefault());
      receiptWindow.webContents.setWindowOpenHandler(() => ({
        action: "deny",
      }));
      try {
        await receiptWindow.loadURL(
          "data:text/html;charset=utf-8," + encodeURIComponent(html),
        );
        return await sendReceiptCopy(receiptWindow.webContents);
      } finally {
        if (!receiptWindow.isDestroyed()) receiptWindow.destroy();
      }
    },
  );
  let hasarBusy = false;
  async function withHasar<T>(
    use: (session: HasarSerialSession, port: string) => Promise<T>,
  ): Promise<T> {
    const printer = devices.hasarPrinter();
    if (hasarBusy) throw new Error("HASAR_PORT_BUSY");
    hasarBusy = true;
    let session: HasarSerialSession | undefined;
    try {
      session = new HasarSerialSession(printer);
      await session.open();
      return await use(session, printer.port);
    } finally {
      try {
        await session?.close();
      } finally {
        hasarBusy = false;
      }
    }
  }
  ipcMain.handle(NativeChannel.Diagnostic, (event) => {
    validateIpcSender(event);
    return createDiagnostic(process.platform, process.versions.electron);
  });
  ipcMain.handle(
    NativeChannel.SaveReceiptPdf,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      const receipt = validateReceiptRequest(payload, true);
      const receiptWindow = new BrowserWindow({
        show: false,
        skipTaskbar: true,
        webPreferences: {
          contextIsolation: true,
          nodeIntegration: false,
          sandbox: true,
          webSecurity: true,
        },
      });
      receiptWindow.webContents.on("will-navigate", (navigationEvent) =>
        navigationEvent.preventDefault(),
      );
      receiptWindow.webContents.setWindowOpenHandler(() => ({
        action: "deny",
      }));
      try {
        // Electron's loadURL promise completes after load; printToPDF returns the PDF bytes.
        // https://www.electronjs.org/docs/latest/api/browser-window#winloadurlurl-options
        // https://www.electronjs.org/docs/latest/api/web-contents#contentsprinttopdfoptions
        const electronicInvoice =
          receipt.fiscal?.saleDocumentType === "ElectronicInvoice";
        const html = await createReceiptPreviewHtml(payload);
        await receiptWindow.loadURL(
          `data:text/html;charset=utf-8,${encodeURIComponent(html)}`,
        );
        const pdf = await receiptWindow.webContents.printToPDF({
          printBackground: true,
          pageSize: electronicInvoice ? "A4" : { width: 3.15, height: 11.7 },
          margins: electronicInvoice
            ? { top: 0, bottom: 0, left: 0, right: 0 }
            : { top: 0.12, bottom: 0.12, left: 0.12, right: 0.12 },
        });
        const directory = app.getPath("downloads");
        await mkdir(directory, { recursive: true });
        const fiscalName = receipt.fiscal
          ? `${receipt.fiscal.voucherType === 3 || receipt.fiscal.voucherType === 8 ? "nota-credito" : receipt.fiscal.saleDocumentType === "ElectronicInvoice" ? "factura" : "ticket-fiscal"}-homo-${receipt.fiscal.voucherType === 1 || receipt.fiscal.voucherType === 3 ? "a" : "b"}-${receipt.fiscal.pointOfSale.toString().padStart(5, "0")}-${receipt.fiscal.number.toString().padStart(8, "0")}`
          : "ticket-no-fiscal";
        const filePath = path.join(
          directory,
          `${fiscalName}${receipt.copy ? "-copia" : ""}-${randomUUID()}.pdf`,
        );
        await writeFile(filePath, pdf, { flag: "wx" });
        return { path: filePath };
      } finally {
        receiptWindow.destroy();
      }
    },
  );
  ipcMain.handle(
    NativeChannel.SaveShiftReportPdf,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      const report = validateShiftClosingReport(payload);
      const reportWindow = new BrowserWindow({
        show: false,
        skipTaskbar: true,
        webPreferences: {
          contextIsolation: true,
          nodeIntegration: false,
          sandbox: true,
          webSecurity: true,
        },
      });
      reportWindow.webContents.on("will-navigate", (navigationEvent) =>
        navigationEvent.preventDefault(),
      );
      reportWindow.webContents.setWindowOpenHandler(() => ({ action: "deny" }));
      try {
        await reportWindow.loadURL(
          `data:text/html;charset=utf-8,${encodeURIComponent(shiftClosingHtml(report))}`,
        );
        const pdf = await reportWindow.webContents.printToPDF({
          printBackground: true,
          pageSize: "A4",
        });
        const directory = app.getPath("downloads");
        await mkdir(directory, { recursive: true });
        const prefix =
          report.isComplete === false
            ? "resumen-caja-en-curso"
            : "rendicion-caja";
        const filePath = path.join(
          directory,
          `${prefix}-${report.shiftId}-${randomUUID()}.pdf`,
        );
        await writeFile(filePath, pdf, { flag: "wx" });
        return { path: filePath };
      } finally {
        reportWindow.destroy();
      }
    },
  );
  ipcMain.handle(
    NativeChannel.PrintShiftReport,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      const report = validateShiftClosingReport(payload);
      const assigned = await synchronizeDevices();
      if (!assigned.printer) throw new Error("PRINTER_NOT_CONFIGURED");
      const lines = shiftClosingLines(report);
      if (assigned.printer.kind === "hasar") {
        return withHasar(async (session, port) => {
          const wrapped = lines.flatMap(
            (line) => line.match(/.{1,45}/g) ?? [""],
          );
          await issueHasarNonFiscalTicket(session, wrapped);
          return { port };
        });
      }
      if (assigned.printer.kind === "escpos") {
        const ascii = lines
          .join("\n")
          .normalize("NFD")
          .replace(/\p{Mn}/gu, "")
          .replace(/[^\x20-\x7e\n]/g, "?");
        const bytes = Buffer.concat([
          Buffer.from([0x1b, 0x40]),
          Buffer.from(`${ascii}\n\n\n`, "ascii"),
          Buffer.from([0x1d, 0x56, 0x00]),
        ]);
        return sendSerialBytes(bytes, undefined, devices.escPosPrinter());
      }
      return sendSerialBytes(
        Buffer.from(`${lines.join("\r\n")}\r\n\r\n`, "utf8"),
        undefined,
        devices.textPrinter(),
      );
    },
  );
  ipcMain.handle(NativeChannel.DeviceAvailability, async (event) => {
    validateIpcSender(event);
    return synchronizeDevices();
  });
  ipcMain.handle(NativeChannel.ReadSerialScale, async (event) => {
    validateIpcSender(event);
    await synchronizeDevices();
    return devices.readScaleAsync();
  });
  ipcMain.handle(NativeChannel.ReadVirtualQr, async (event) => {
    validateIpcSender(event);
    await synchronizeDevices();
    return devices.readQrAsync();
  });
  ipcMain.handle(
    NativeChannel.PrintSerialReceipt,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      await synchronizeDevices();
      const receipt = validateReceiptRequest(payload);
      return sendSerialReceipt(receipt, undefined, devices.textPrinter());
    },
  );
  ipcMain.handle(
    NativeChannel.PrintThermalReceipt,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      await synchronizeDevices();
      const receipt = validateReceiptRequest(payload);
      return sendEscPosReceipt(receipt, devices.escPosPrinter());
    },
  );
  ipcMain.handle(NativeChannel.HasarSaleAvailability, async (event) => {
    validateIpcSender(event);
    const assigned = await synchronizeDevices();
    return {
      port: assigned.printer?.kind === "hasar" ? assigned.printer.port : null,
    };
  });
  ipcMain.handle(
    NativeChannel.PrintHasarSaleReceipt,
    async (event, payload: unknown) => {
      validateIpcSender(event);
      await synchronizeDevices();
      const receipt = validateReceiptRequest(payload);
      return withHasar(async (session, port) => {
        const result = await printHasarSaleWithLedger(
          receipt,
          path.join(app.getPath("userData"), "hasar-sale-prints"),
          async (document) => {
            if (document.kind === "fiscal") {
              const printed = await issueHasarFiscalTicket(
                session,
                document.ticket,
                { allowFiscalized: true },
              );
              return {
                kind: "fiscal" as const,
                number: printed.number,
                trainingMode: printed.trainingMode,
                total: receipt.total,
              };
            }
            const printed = await issueHasarNonFiscalTicket(
              session,
              document.lines,
            );
            return {
              kind: "nonFiscal" as const,
              number: null,
              trainingMode: printed.trainingMode,
              total: receipt.total,
            };
          },
        );
        return { ...result, port };
      });
    },
  );
}

function registerApplicationProtocol(
  apiOrigin: string,
  terminalCredential?: string,
  companyCode?: string,
  offline?:OfflineCoordinator,
): void {
  const webRoot = path.join(__dirname, "..", "web");

  protocol.handle("app", async (request) => {
    const backendUrl = toBackendUrl(request.url, apiOrigin, companyCode);
    if (backendUrl) {
      if(offline&&request.method==="POST"&&new URL(request.url).pathname==="/api/cashier-shifts/current/close"){try{await offline.beforeClose();}catch(error){const code=error instanceof Error&&["OFFLINE_PENDING_SYNC","OFFLINE_DRAFT_PENDING"].includes(error.message)?error.message:"OFFLINE_STORAGE_ERROR";return Response.json({error:{code,message:"Revisá la continuidad antes de cerrar la caja",details:[]}},{status:409});}}
      const response=await net.fetch(
        toBackendRequest(request, {
          terminalCredential,
          backendOrigin: apiOrigin,
          companyCode,
        }),
      );
      if(offline)await offline.observe(request,response).catch(()=>{offline.storageFailure();console.warn("No se pudo actualizar la continuidad local; requiere revisión.");});
      return response;
    }

    if (request.method !== "GET") {
      return new Response(null, { status: 405 });
    }

    try {
      const asset = resolveAppAsset(webRoot, request.url);
      const response = await net.fetch(pathToFileURL(asset).toString());
      const headers = new Headers(response.headers);
      const isApplicationDocument = path.basename(asset) === "index.html";
      const nonce = isApplicationDocument
        ? randomBytes(32).toString("base64url")
        : undefined;
      headers.set(
        "Content-Security-Policy",
        createContentSecurityPolicy(nonce),
      );

      if (nonce) {
        const html = (await response.text()).replace(
          "<app-root",
          `<app-root ngCspNonce="${nonce}"`,
        );
        return new Response(html, { headers, status: response.status });
      }

      return new Response(response.body, { headers, status: response.status });
    } catch {
      return new Response(null, { status: 400 });
    }
  });
}

function createWindow(initialUrl=initialUrlForProfile(profile)): BrowserWindow {
  const window = new BrowserWindow({
    title: "RI POS",
    height: 800,
    show: false,
    webPreferences: createSecureWebPreferences(
      path.join(__dirname, "preload.js"),
    ),
    width: 1280,
  });

  window.webContents.on("will-navigate", (event, url) => {
    if (!isAllowedNavigation(url)) event.preventDefault();
  });
  window.webContents.setWindowOpenHandler(() => ({ action: "deny" }));
  window.once("ready-to-show", () => {
    window.maximize();
    window.show();
  });
  void window.loadURL(initialUrl);
  return window;
}

app
  .whenReady()
  .then(async () => {
    const userAgent = toAsciiUserAgent(app.userAgentFallback);
    app.userAgentFallback = userAgent;
    session.defaultSession.setUserAgent(userAgent);
    const configPath = resolveConfigPath(process.argv);
    const installation=app.isPackaged && !configPath ? await configureInstallation(app.getPath("userData")) : undefined;
    if(app.isPackaged&&!configPath&&!installation){app.quit();return;}
    const deploymentConfig = installation?.config ?? parseDeploymentConfig(
      configPath
        ? (JSON.parse(readFileSync(configPath, "utf8")) as unknown)
        : undefined,
      app.isPackaged,
    );
    const pin = deploymentConfig.trustedCertificateSha256;
    if (pin) {
      session.defaultSession.setCertificateVerifyProc((request, callback) => {
        callback(verifyPinnedApiCertificate(deploymentConfig.apiOrigin, pin, request.hostname, request.certificate.data));
      });
    }
    const terminalCredential = installation?.identity.credential ?? await loadTerminalCredential(
      app.getPath("userData"),
      initialTerminalCredential,
      safeStorage,
    );
    session.defaultSession.setPermissionCheckHandler(() => false);
    session.defaultSession.setPermissionRequestHandler(
      (_webContents, _permission, callback) => callback(false),
    );
    const offline=deploymentConfig.companyCode&&terminalCredential?new OfflineCoordinator(new OfflineJournal(path.join(app.getPath("userData"),"offline"),safeStorage,createHash("sha256").update(deploymentConfig.apiOrigin+"|"+deploymentConfig.companyCode+"|"+terminalCredential).digest("hex")),deploymentConfig.apiOrigin,deploymentConfig.companyCode,terminalCredential,(request)=>net.fetch(request),()=>devices.readScaleAsync()):undefined;
    const unavailable={supported:false,connection:"checking",available:false,pending:0,entries:[]};
    ipcMain.handle(NativeChannel.OfflineWeigh,async(event,productId)=>{validateIpcSender(event);if(!offline||typeof productId!=="string")throw Error("OFFLINE_NOT_CONFIGURED");await synchronizeDevices();return offline.weigh(productId);});
    ipcMain.handle(NativeChannel.OfflineStatus,async(event)=>{validateIpcSender(event);return offline?offline.view():unavailable;});
    ipcMain.handle(NativeChannel.OfflineSync,async(event)=>{validateIpcSender(event);if(offline)await offline.tick();return offline?offline.view():unavailable;});
    ipcMain.handle(NativeChannel.OfflineSaveDraft,async(event,input)=>{validateIpcSender(event);if(!offline)throw Error("OFFLINE_NOT_CONFIGURED");await offline.journal.saveDraft(input);});
    ipcMain.handle(NativeChannel.OfflineCommit,async(event,input)=>{validateIpcSender(event);if(!offline)throw Error("OFFLINE_NOT_CONFIGURED");return offline.commit(input);});
    registerApplicationProtocol(deploymentConfig.apiOrigin, terminalCredential, deploymentConfig.companyCode,offline);
    const devices = new TerminalDevices();
    let synchronization: Promise<AssignedDevices> | undefined;
    function synchronizeDevices(): Promise<AssignedDevices> {
      if (!synchronization) {
        synchronization = (async () => {
          try {
            const assigned = await fetchAssignedDevices(
              deploymentConfig.apiOrigin,
              terminalCredential,
              (request) => net.fetch(request),
              deploymentConfig.companyCode,
            );
            await devices.apply(assigned);
            return assigned;
          } catch (error) {
            const state=offline?await offline.journal.read().catch(()=>undefined):undefined;
            const cached=state?.current?state.packets[state.current]:undefined;
            if(cached&&state?.enabled&&Date.now()+state.offset<=Date.parse(cached.snapshot.expiresAtUtc)){await devices.apply(cached.devices);return cached.devices;}
            await devices.apply(noDevices);
            throw error;
          } finally {
            synchronization = undefined;
          }
        })();
      }
      return synchronization;
    }
    registerNativeApi(devices, synchronizeDevices);
    app.on("before-quit", () => {
      void devices.stop();
    });
    if(offline){await offline.tick();const timer=setInterval(()=>{void offline.tick();},10000);timer.unref();app.once("before-quit",()=>clearInterval(timer));}
    const offlineView=offline?await offline.view():undefined;
    createWindow(offlineView?.available&&offlineView.connection==="offline"?"app://bundle/offline":initialUrlForProfile(profile));
    starting=false;

    app.on("activate", () => {
      if (BrowserWindow.getAllWindows().length === 0) createWindow();
    });
  })
  .catch((error: unknown) => {
    const message =
      error instanceof Error ? error.message : "POS startup failed";
    console.error(message);
    dialog.showErrorBox("No se pudo iniciar RI POS", message);
    app.quit();
  });

app.on("window-all-closed", () => {
  if (!starting && process.platform !== "darwin") app.quit();
});
