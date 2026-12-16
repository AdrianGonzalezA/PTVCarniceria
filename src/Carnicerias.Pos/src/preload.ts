import type {OfflineInput} from "./offline-journal";
import { contextBridge, ipcRenderer } from 'electron';
import type { CarniceriasNativeApi } from './native-api';
import { NativeChannel } from './native-api';
import type { ReceiptRequest } from './receipt-pdf';
import type { ShiftClosingReport } from './shift-closing-report';

const nativeApi: CarniceriasNativeApi = Object.freeze({
  offlineWeigh:(productId:string)=>ipcRenderer.invoke(NativeChannel.OfflineWeigh,productId),
  offlineStatus:()=>ipcRenderer.invoke(NativeChannel.OfflineStatus),
  offlineSync:()=>ipcRenderer.invoke(NativeChannel.OfflineSync),
  offlineSaveDraft:(input:Omit<OfflineInput,"occurredAtUtc">)=>ipcRenderer.invoke(NativeChannel.OfflineSaveDraft,input),
  offlineCommit:(input:Omit<OfflineInput,"occurredAtUtc">)=>ipcRenderer.invoke(NativeChannel.OfflineCommit,input),
  getDiagnostic: () => ipcRenderer.invoke(NativeChannel.Diagnostic),
  printReceiptCopy: (request:ReceiptRequest)=>ipcRenderer.invoke(NativeChannel.PrintReceiptCopy,request),
  previewReceipt: (request: ReceiptRequest) => ipcRenderer.invoke(NativeChannel.PreviewReceipt, request),
  saveReceiptPdf: (request: ReceiptRequest) => ipcRenderer.invoke(NativeChannel.SaveReceiptPdf, request),
  saveShiftReportPdf: (report: ShiftClosingReport) =>
    ipcRenderer.invoke(NativeChannel.SaveShiftReportPdf, report),
  printShiftReport: (report: ShiftClosingReport) =>
    ipcRenderer.invoke(NativeChannel.PrintShiftReport, report),
  readSerialScale: () => ipcRenderer.invoke(NativeChannel.ReadSerialScale),
  readVirtualQr: () => ipcRenderer.invoke(NativeChannel.ReadVirtualQr),
  getDeviceAvailability: () => ipcRenderer.invoke(NativeChannel.DeviceAvailability),
  printSerialReceipt: (request: ReceiptRequest) => ipcRenderer.invoke(NativeChannel.PrintSerialReceipt, request),
  printThermalReceipt: (request: ReceiptRequest) => ipcRenderer.invoke(NativeChannel.PrintThermalReceipt, request),
  getHasarSaleAvailability: () => ipcRenderer.invoke(NativeChannel.HasarSaleAvailability),
  printHasarSaleReceipt: (request: ReceiptRequest) =>
    ipcRenderer.invoke(NativeChannel.PrintHasarSaleReceipt, request),
});

contextBridge.exposeInMainWorld('carnicerias', nativeApi);
