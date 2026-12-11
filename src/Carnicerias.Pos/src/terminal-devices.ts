import { toBackendUrl } from './app-protocol';
import type { ScaleDeviceConfig, SerialDeviceConfig } from './deployment-config';
import { SerialScale, type ScaleReading } from './serial-scale';
import { requestVirtualDevice, virtualDevicePipe, type VirtualDeviceResponse } from './virtual-device-protocol';

export interface AssignedPrinter extends SerialDeviceConfig {
  readonly kind: 'text' | 'hasar' | 'escpos';
  readonly paperWidthMm?: 58 | 80 | null;
}

export interface AssignedDevices {
  readonly scale: ScaleDeviceConfig | null;
  readonly printer: AssignedPrinter | null;
}

export const noDevices: AssignedDevices = { scale: null, printer: null };
const baudRates = new Set([1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200]);

function record(value: unknown): Record<string, unknown> {
  if (typeof value !== 'object' || value === null || Array.isArray(value))
    throw new Error('POS_DEVICE_CONFIG_INVALID');
  return value as Record<string, unknown>;
}

function serial(value: unknown): SerialDeviceConfig {
  const input = record(value);
  if (typeof input.port !== 'string' || !/^COM[1-9][0-9]{0,2}$/iu.test(input.port) ||
      typeof input.baudRate !== 'number' || !baudRates.has(input.baudRate))
    throw new Error('POS_DEVICE_CONFIG_INVALID');
  return { port: input.port.toUpperCase(), baudRate: input.baudRate };
}

export function parseAssignedDevices(value: unknown): AssignedDevices {
  const devices = record(record(value).devices);
  if (!Object.hasOwn(devices, 'scale') || !Object.hasOwn(devices, 'printer'))
    throw new Error('POS_DEVICE_CONFIG_INVALID');
  const scale = devices.scale === null ? null : (() => {
    const input = record(devices.scale);
    if (input.driver !== undefined && input.driver !== 'serial-scale' &&
        input.driver !== 'virtual-scale') throw new Error('POS_DEVICE_CONFIG_INVALID');
    return { ...serial(input), ...(input.driver ? { driver: input.driver } : {}) } as ScaleDeviceConfig;
  })();
  let printer: AssignedPrinter | null = null;
  if (devices.printer !== null) {
    const input = record(devices.printer);
    const setting = serial(input);
    if ((input.kind !== 'text' && input.kind !== 'hasar' && input.kind !== 'escpos') ||
        (input.kind === 'hasar' && setting.baudRate !== 9600) ||
        (input.kind === 'escpos' ? ![58, 80].includes(Number(input.paperWidthMm))
          : input.paperWidthMm != null))
      throw new Error('POS_DEVICE_CONFIG_INVALID');
    printer = { ...setting, kind: input.kind,
      ...(input.kind === 'escpos' ? { paperWidthMm: input.paperWidthMm as 58 | 80 } : {}) };
  }
  if (scale && printer && scale.port === printer.port)
    throw new Error('POS_DEVICE_CONFIG_INVALID');
  return { scale, printer };
}

export async function fetchAssignedDevices(apiOrigin: string, credential: string | undefined,
  send: (request: Request) => Promise<Response>, companyCode?:string): Promise<AssignedDevices> {
  if (!credential) return noDevices;
  const request = new Request(toBackendUrl('app://bundle/api/pos-terminals/current', apiOrigin, companyCode)!, {
    headers: { 'X-Pos-Terminal-Credential': credential },
    cache: 'no-store', signal: AbortSignal.timeout(5000),
  });
  const response = await send(request);
  if (!response.ok) throw new Error('POS_DEVICE_CONFIG_UNAVAILABLE');
  return parseAssignedDevices(await response.json() as unknown);
}

interface ScaleReader {
  start(): void;
  stop(): Promise<void>;
  read(): ScaleReading;
}

export class TerminalDevices {
  private scale: ScaleReader | undefined;
  private settings: AssignedDevices = noDevices;

  constructor(private readonly createScale: (config: SerialDeviceConfig) => ScaleReader =
    (config) => new SerialScale(undefined, config),
    private readonly readVirtual: () => Promise<VirtualDeviceResponse> =
      () => requestVirtualDevice(virtualDevicePipe, { action: 'read-scale' }),
    private readonly readVirtualQr: () => Promise<VirtualDeviceResponse> =
      () => requestVirtualDevice(virtualDevicePipe, { action: 'read-qr' })) {}

  availability(): AssignedDevices { return this.settings; }

  async apply(settings: AssignedDevices): Promise<void> {
    const previous = this.settings.scale;
    if (previous?.port !== settings.scale?.port ||
        previous?.baudRate !== settings.scale?.baudRate ||
        previous?.driver !== settings.scale?.driver) {
      await this.scale?.stop();
      this.scale = settings.scale && settings.scale.driver !== 'virtual-scale'
        ? this.createScale(settings.scale) : undefined;
      this.scale?.start();
    }
    this.settings = settings;
  }

  readScale(): ScaleReading {
    if (!this.scale) throw new Error('SERIAL_SCALE_NOT_CONFIGURED');
    return this.scale.read();
  }

  async readScaleAsync(): Promise<ScaleReading> {
    if (!this.settings.scale) throw new Error('SERIAL_SCALE_NOT_CONFIGURED');
    if (this.settings.scale.driver !== 'virtual-scale') return this.readScale();
    const response = await this.readVirtual();
    if (!response.ok || !('reading' in response)) throw new Error('VIRTUAL_SCALE_UNAVAILABLE');
    const reading = response.reading;
    if (!Number.isFinite(reading.weightKg) || reading.weightKg <= 0 ||
        reading.weightKg > 10000 || typeof reading.stable !== 'boolean' ||
        !Number.isFinite(Date.parse(reading.observedAtUtc)) ||
        Date.now() - Date.parse(reading.observedAtUtc) > 30000)
      throw new Error('VIRTUAL_SCALE_INVALID_READING');
    return reading;
  }

  async readQrAsync(): Promise<{ readonly payload: string; readonly companyId: string }> {
    if (this.settings.scale?.driver !== 'virtual-scale')
      throw new Error('VIRTUAL_QR_NOT_CONFIGURED');
    const response = await this.readVirtualQr();
    if (!response.ok) throw new Error(response.error === 'QR_NOT_READY'
      ? 'VIRTUAL_QR_NOT_READY' : 'VIRTUAL_QR_UNAVAILABLE');
    if (!('qrPayload' in response) || typeof response.qrPayload !== 'string' ||
        response.qrPayload.length > 1500 || !response.qrPayload.includes('\n') ||
        typeof response.companyId !== 'string' || !response.companyId)
      throw new Error('VIRTUAL_QR_INVALID');
    return { payload: response.qrPayload, companyId: response.companyId };
  }

  textPrinter(): SerialDeviceConfig {
    if (this.settings.printer?.kind !== 'text') throw new Error('PRINTER_NOT_CONFIGURED');
    return this.settings.printer;
  }

  hasarPrinter(): SerialDeviceConfig {
    if (this.settings.printer?.kind !== 'hasar') throw new Error('HASAR_PRINTER_NOT_CONFIGURED');
    return this.settings.printer;
  }

  escPosPrinter(): AssignedPrinter & { readonly paperWidthMm: 58 | 80 } {
    if (this.settings.printer?.kind !== 'escpos') throw new Error('THERMAL_PRINTER_NOT_CONFIGURED');
    return this.settings.printer as AssignedPrinter & { readonly paperWidthMm: 58 | 80 };
  }

  async stop(): Promise<void> { await this.apply(noDevices); }
}
