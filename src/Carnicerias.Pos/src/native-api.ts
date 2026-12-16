import type { OfflineView } from "./offline-coordinator";
import type { OfflineInput, OfflineEntry } from "./offline-journal";
import type {ReceiptCopyPrintResult} from './receipt-copy-print';
import type { ReceiptRequest } from './receipt-pdf';
import type { ScaleReading } from './serial-scale';
import type { HasarSalePrintResult } from './hasar-sale-ledger';
import type { AssignedDevices } from './terminal-devices';
import type { ShiftClosingReport } from './shift-closing-report';

export interface NativeDiagnostic {
  readonly electronVersion: string;
  readonly platform: NodeJS.Platform;
  readonly status: 'ready';
}

export interface CarniceriasNativeApi {
  readonly offlineWeigh:(productId:string)=>Promise<{quantity:number;weighingToken:string}>;
  readonly offlineStatus:()=>Promise<OfflineView>;
  readonly offlineSync:()=>Promise<OfflineView>;
  readonly offlineSaveDraft:(input:Omit<OfflineInput,"occurredAtUtc">)=>Promise<void>;
  readonly offlineCommit:(input:Omit<OfflineInput,"occurredAtUtc">)=>Promise<OfflineEntry>;
  readonly getDiagnostic: () => Promise<NativeDiagnostic>;
  readonly printReceiptCopy: (request:ReceiptRequest)=>Promise<ReceiptCopyPrintResult>;
  readonly previewReceipt: (request: ReceiptRequest) => Promise<void>;
  readonly saveReceiptPdf: (request: ReceiptRequest) => Promise<{ readonly path: string }>;
  readonly saveShiftReportPdf: (report: ShiftClosingReport) => Promise<{ readonly path: string }>;
  readonly printShiftReport: (report: ShiftClosingReport) => Promise<{ readonly port: string }>;
  readonly readSerialScale: () => Promise<ScaleReading>;
  readonly readVirtualQr: () => Promise<{ readonly payload: string; readonly companyId: string }>;
  readonly getDeviceAvailability: () => Promise<AssignedDevices>;
  readonly printSerialReceipt: (request: ReceiptRequest) => Promise<{
    readonly port: string; readonly bytesWritten: number;
    readonly confirmation: 'drained' | 'write-only';
  }>;
  readonly printThermalReceipt: (request: ReceiptRequest) => Promise<{
    readonly port: string; readonly bytesWritten: number;
    readonly confirmation: 'drained' | 'write-only';
  }>;
  readonly getHasarSaleAvailability: () => Promise<{ readonly port: string | null }>;
  readonly printHasarSaleReceipt: (request: ReceiptRequest) => Promise<HasarSalePrintResult & {
    readonly port: string;
  }>;
}

export const enum NativeChannel {
  OfflineWeigh = 'carnicerias:offline-weigh',
  OfflineSaveDraft = 'carnicerias:offline-save-draft',
  OfflineStatus = 'carnicerias:offline-status',
  OfflineSync = 'carnicerias:offline-sync',
  OfflineCommit = 'carnicerias:offline-commit',
  Diagnostic = 'carnicerias:diagnostic',
  PreviewReceipt = 'carnicerias:preview-receipt',
  PrintReceiptCopy = 'carnicerias:print-receipt-copy',
  SaveReceiptPdf = 'carnicerias:save-receipt-pdf',
  SaveShiftReportPdf = 'carnicerias:save-shift-report-pdf',
  PrintShiftReport = 'carnicerias:print-shift-report',
  ReadSerialScale = 'carnicerias:read-serial-scale',
  ReadVirtualQr = 'carnicerias:read-virtual-qr',
  DeviceAvailability = 'carnicerias:device-availability',
  PrintSerialReceipt = 'carnicerias:print-serial-receipt',
  PrintThermalReceipt = 'carnicerias:print-thermal-receipt',
  HasarSaleAvailability = 'carnicerias:hasar-sale-availability',
  PrintHasarSaleReceipt = 'carnicerias:print-hasar-sale-receipt',
}
