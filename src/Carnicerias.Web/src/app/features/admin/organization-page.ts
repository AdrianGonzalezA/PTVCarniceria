import {CompanySiteContext} from '../../core/saas/company-site-context';
import { CompanyBrand } from '../../core/company/company-brand';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AdminAreaTabs } from './admin-area-tabs';
import { Observable } from 'rxjs';
import { AdminBranch, AdminCompany, AdminOrganizationClient } from '../../core/admin/admin-organization-client';
import { AdminTerminal, AdminTerminalClient, AdminTerminalUpdate, ProvisionedTerminal } from '../../core/admin/admin-terminal-client';
import { AdminBranchDeviceClient, BranchDevice, BranchDeviceChanges } from '../../core/admin/admin-branch-device-client';
import { CurrentSession, SessionClient } from '../../core/session/session-client';
import { AdminDetailDialog } from './admin-detail-dialog';

type OrganizationAction =
  | { kind: 'branch'; branch: AdminBranch }
  | { kind: 'terminal' | 'rotate' | 'activation'; terminal: AdminTerminal };

@Component({
  selector: 'app-organization-page',
  imports: [CompanyBrand, RouterLink, AdminAreaTabs, AdminDetailDialog, ReactiveFormsModule],
  templateUrl: './organization-page.html',
  styleUrls: ['./admin-page.scss', './categories-page.scss', './organization-page.scss'],
})
export class OrganizationPage implements OnInit {
  protected readonly canActivateSaas=!!inject(CompanySiteContext).code;
  protected readonly shownActivation=signal<{code:string;expiresAtUtc:string}|null>(null);
  protected activationExpiry(value:string):string{return new Date(value).toLocaleString('es-AR',{timeZone:'America/Argentina/Buenos_Aires'});}
  protected activateTerminal(terminal:AdminTerminal):void{if(!this.terminalActionId()&&!this.shownCredential()&&!this.shownActivation())this.pendingAction.set({kind:'activation',terminal});}
  private executeActivation(terminal:AdminTerminal):void {
    const company=this.selectedCompany();const branch=this.selectedTerminalBranch();if(!company||!branch||this.terminalActionId())return;
    this.terminalActionId.set(terminal.id);this.actionError.set(null);
    this.terminalsClient.activation(company.id,branch.id,terminal.id).subscribe({next:code=>{this.shownActivation.set(code);this.terminalActionId.set(null);this.pendingAction.set(null);},error:(error:HttpErrorResponse)=>{this.terminalActionId.set(null);this.pendingAction.set(null);this.actionError.set(error.error?.error?.code==='TERMINAL_HAS_OPEN_OPERATIONS'?'Cerrá los tickets y la caja antes de generar el código.':'No se pudo generar el código de activación.');}});
  }
  private readonly client = inject(AdminOrganizationClient);
  private readonly terminalsClient = inject(AdminTerminalClient);
  private readonly branchDevicesClient = inject(AdminBranchDeviceClient);
  private readonly sessions = inject(SessionClient);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly branchForm = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
  });
  protected readonly terminalForm = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(120)]],
  });
  protected readonly devicesForm = this.formBuilder.nonNullable.group({
    scaleDeviceId: '', printerDeviceId: '',
  });
  protected readonly catalogForm = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    type: 'printer', driver: 'escpos', port: 'COM1', baudRate: 9600,
    paperWidthMm: 80, isActive: true,
  });
  protected readonly catalogDevices = signal<readonly BranchDevice[]>([]);
  protected readonly catalogOpen = signal(false);
  protected readonly catalogLoading = signal(false);
  protected readonly catalogError = signal<string | null>(null);
  protected readonly catalogEditorOpen = signal(false);
  protected readonly editingCatalogDevice = signal<BranchDevice | null>(null);
  protected readonly catalogSaving = signal(false);
  protected readonly session = signal<CurrentSession | null>(null);
  protected readonly companies = signal<readonly AdminCompany[]>([]);
  protected readonly companiesLoading = signal(true);
  protected readonly companiesError = signal<string | null>(null);
  protected readonly selectedCompany = signal<AdminCompany | null>(null);
  protected readonly branches = signal<readonly AdminBranch[]>([]);
  protected readonly branchesLoading = signal(false);
  protected readonly branchesError = signal<string | null>(null);
  protected readonly branchEditorOpen = signal(false);
  protected readonly editingBranch = signal<AdminBranch | null>(null);
  protected readonly branchSaving = signal(false);
  protected readonly branchActionId = signal<string | null>(null);
  protected readonly actionMessage = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly selectedTerminalBranch = signal<AdminBranch | null>(null);
  protected readonly terminals = signal<readonly AdminTerminal[]>([]);
  protected readonly terminalsLoading = signal(false);
  protected readonly terminalsError = signal<string | null>(null);
  protected readonly terminalEditorOpen = signal(false);
  protected readonly editingTerminal = signal<AdminTerminal | null>(null);
  protected readonly terminalSaving = signal(false);
  protected readonly terminalActionId = signal<string | null>(null);
  protected readonly deviceEditorTerminal = signal<AdminTerminal | null>(null);
  protected readonly devicesSaving = signal(false);
  protected readonly devicesError = signal<string | null>(null);
  protected readonly shownCredential = signal<string | null>(null);
  protected readonly pendingAction = signal<OrganizationAction | null>(null);

  ngOnInit(): void {
    this.sessions.current().subscribe({
      next: (session) => {
        if (!session.context?.permissions.includes('organization.manage')) {
          void this.router.navigateByUrl('/');
          return;
        }
        this.session.set(session);
        this.loadCompanies();
      },
      error: () => void this.router.navigateByUrl('/'),
    });
  }

  protected selectCompany(company: AdminCompany): void {
    this.selectedCompany.set(company);
    this.branchEditorOpen.set(false);
    this.closeTerminals();
    this.loadBranches(company.id);
  }

  protected closeCompany(): void {
    if (this.branchSaving() || this.branchActionId() || this.selectedTerminalBranch()) return;
    this.selectedCompany.set(null);
    this.branches.set([]);
  }

  protected startCreateBranch(): void {
    this.editingBranch.set(null);
    this.branchForm.reset({ name: '' });
    this.actionError.set(null);
    this.branchEditorOpen.set(true);
  }

  protected startEditBranch(branch: AdminBranch): void {
    this.editingBranch.set(branch);
    this.branchForm.reset({ name: branch.name });
    this.actionError.set(null);
    this.branchEditorOpen.set(true);
  }

  protected cancelBranch(): void {
    if (!this.branchSaving()) this.branchEditorOpen.set(false);
  }

  protected saveBranch(): void {
    const company = this.selectedCompany();
    const name = this.branchForm.controls.name.value.trim();
    if (!company || this.branchSaving() || this.branchForm.invalid || !name) {
      this.branchForm.markAllAsTouched();
      return;
    }
    const editing = this.editingBranch();
    this.branchSaving.set(true);
    this.actionError.set(null);
    const operation = editing
      ? this.client.updateBranch(company.id, editing.id, { name })
      : this.client.createBranch(company.id, name);
    operation.subscribe({
      next: (branch) => {
        if (editing) this.branches.set(this.branches().map((item) =>
          item.id === branch.id ? branch : item));
        else {
          this.branches.set([...this.branches(), branch].sort((a, b) => a.name.localeCompare(b.name)));
          this.replaceCompany({ ...company, activeBranchCount: company.activeBranchCount + 1 });
        }
        this.branchSaving.set(false);
        this.branchEditorOpen.set(false);
        this.actionMessage.set(editing ? 'Sucursal actualizada.' : 'Sucursal creada.');
      },
      error: (error: HttpErrorResponse) => {
        this.branchSaving.set(false);
        this.actionError.set(error.status === 409 ? 'Ya existe una sucursal con ese nombre.' :
          'No se pudo guardar la sucursal. Intentá de nuevo.');
      },
    });
  }

  protected toggleBranch(branch: AdminBranch): void {
    const company = this.selectedCompany();
    if (!company || this.branchActionId() ||
        (this.session()?.context?.companyId === company.id &&
         this.session()?.context?.branchId === branch.id)) return;
    this.pendingAction.set({ kind: 'branch', branch });
  }

  private executeBranchToggle(branch: AdminBranch): void {
    const company = this.selectedCompany();
    if (!company || this.branchActionId()) return;
    this.branchActionId.set(branch.id);
    this.actionError.set(null);
    this.client.updateBranch(company.id, branch.id, { isActive: !branch.isActive }).subscribe({
      next: (updated) => {
        this.branches.set(this.branches().map((item) => item.id === updated.id ? updated : item));
        this.replaceCompany({ ...company,
          activeBranchCount: company.activeBranchCount + (updated.isActive ? 1 : -1) });
        this.branchActionId.set(null);
        this.pendingAction.set(null);
        this.actionMessage.set(updated.isActive ? 'Sucursal activada.' : 'Sucursal inactivada.');
      },
      error: (error: HttpErrorResponse) => {
        this.branchActionId.set(null);
        this.pendingAction.set(null);
        this.actionError.set(this.organizationError(error));
      },
    });
  }

  protected showTerminals(branch: AdminBranch): void {
    const company = this.selectedCompany();
    if (!company) return;
    this.selectedTerminalBranch.set(branch);
    this.terminalEditorOpen.set(false);
    this.deviceEditorTerminal.set(null);
    this.catalogOpen.set(false);
    this.catalogDevices.set([]);
    this.clearCredential();
    this.loadTerminals(company.id, branch.id);
  }

  protected closeTerminals(): void {
    if (this.terminalSaving() || this.terminalActionId() || this.shownCredential() || this.shownActivation() ||
        this.deviceEditorTerminal()) return;
    this.selectedTerminalBranch.set(null);
    this.catalogOpen.set(false);
    this.terminals.set([]);
    this.terminalEditorOpen.set(false);
    this.clearCredential();
  }

  protected clearCredential(): void {
    this.shownCredential.set(null);
    this.shownActivation.set(null);
  }

  protected startCreateTerminal(): void {
    this.editingTerminal.set(null);
    this.terminalForm.reset({ name: '' });
    this.actionError.set(null);
    this.terminalEditorOpen.set(true);
  }

  protected startEditTerminal(terminal: AdminTerminal): void {
    this.editingTerminal.set(terminal);
    this.terminalForm.reset({ name: terminal.name });
    this.actionError.set(null);
    this.terminalEditorOpen.set(true);
  }

  protected cancelTerminal(): void {
    if (!this.terminalSaving()) this.terminalEditorOpen.set(false);
  }

  protected startDeviceEditor(terminal: AdminTerminal): void {
    this.devicesForm.reset({
      scaleDeviceId: terminal.scaleDeviceId ?? '',
      printerDeviceId: terminal.printerDeviceId ?? '',
    });
    this.devicesError.set(null);
    this.loadCatalog();
    this.deviceEditorTerminal.set(terminal);
  }

  protected cancelDeviceEditor(): void {
    if (!this.devicesSaving()) this.deviceEditorTerminal.set(null);
  }

  protected saveDevices(): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    const terminal = this.deviceEditorTerminal();
    if (!company || !branch || !terminal || this.devicesSaving()) return;
    const value = this.devicesForm.getRawValue();
    const devices = { scaleDeviceId: value.scaleDeviceId || null,
      printerDeviceId: value.printerDeviceId || null };
    this.devicesSaving.set(true);
    this.devicesError.set(null);
    this.terminalsClient.configureDevices(company.id, branch.id, terminal.id, devices).subscribe({
      next: (updated) => {
        this.replaceTerminal(updated);
        this.devicesSaving.set(false);
        this.deviceEditorTerminal.set(null);
        this.actionMessage.set('Dispositivos actualizados. Recargá la caja Electron para ver el cambio.');
      },
      error: () => {
        this.devicesSaving.set(false);
        this.devicesError.set('No se pudo guardar la asignación. Revisá el catálogo y los puertos.');
      },
    });
  }

  protected openCatalog(): void {
    this.catalogOpen.set(true);
    this.loadCatalog();
  }

  protected closeCatalog(): void { this.catalogOpen.set(false); }

  protected startCreateCatalogDevice(): void {
    this.editingCatalogDevice.set(null);
    this.catalogForm.reset({ name: '', type: 'printer', driver: 'escpos', port: 'COM1',
      baudRate: 9600, paperWidthMm: 80, isActive: true });
    this.catalogError.set(null);
    this.catalogEditorOpen.set(true);
  }

  protected startEditCatalogDevice(device: BranchDevice): void {
    this.editingCatalogDevice.set(device);
    this.catalogForm.reset({ name: device.name, type: device.type, driver: device.driver,
      port: device.port, baudRate: device.baudRate,
      paperWidthMm: device.paperWidthMm ?? 80, isActive: device.isActive });
    this.catalogError.set(null);
    this.catalogEditorOpen.set(true);
  }

  protected cancelCatalogEditor(): void {
    if (!this.catalogSaving()) this.catalogEditorOpen.set(false);
  }

  protected syncCatalogDeviceType(): void {
    const scale = this.catalogForm.controls.type.value === 'scale';
    this.catalogForm.controls.driver.setValue(scale ? 'serial-scale' : 'escpos');
    this.catalogForm.controls.port.setValue(scale ? 'COM6' : 'COM1');
  }

  protected saveCatalogDevice(): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    if (!company || !branch || this.catalogSaving() || this.catalogForm.invalid) {
      this.catalogForm.markAllAsTouched();
      return;
    }
    const value = this.catalogForm.getRawValue();
    const driver = value.type === 'scale'
      ? value.driver === 'virtual-scale' ? 'virtual-scale' : 'serial-scale'
      : value.driver;
    const changes = { name: value.name.trim(), type: value.type,
      driver, port: driver === 'virtual-scale' ? 'COM99' : value.port.trim().toUpperCase(),
      baudRate: driver === 'hasar' || driver === 'virtual-scale' ? 9600 : value.baudRate,
      paperWidthMm: driver === 'escpos' ? value.paperWidthMm : null,
      isActive: value.isActive } as BranchDeviceChanges;
    if (!changes.name || !/^COM[1-9][0-9]{0,2}$/.test(changes.port)) {
      this.catalogError.set('Ingresá nombre y puerto COM válidos.');
      return;
    }
    const editing = this.editingCatalogDevice();
    this.catalogSaving.set(true);
    this.catalogError.set(null);
    const operation = editing
      ? this.branchDevicesClient.update(company.id, branch.id, editing.id, changes)
      : this.branchDevicesClient.create(company.id, branch.id, changes);
    operation.subscribe({
      next: (device) => {
        this.catalogDevices.set([...this.catalogDevices().filter((item) => item.id !== device.id), device]
          .sort((a, b) => a.name.localeCompare(b.name)));
        this.catalogSaving.set(false);
        this.catalogEditorOpen.set(false);
        this.actionMessage.set('Dispositivo guardado. La caja recibirá la configuración actualizada.');
        if (editing) this.loadTerminals(company.id, branch.id);
      },
      error: (error: HttpErrorResponse) => {
        this.catalogSaving.set(false);
        this.catalogError.set(error.error?.error?.code === 'DEVICE_ASSIGNED_TO_TERMINAL'
          ? 'Primero quitá la asignación de las cajas que usan este dispositivo.'
          : 'No se pudo guardar el dispositivo. Revisá nombre, puerto y controlador.');
      },
    });
  }

  protected printerDevices(): readonly BranchDevice[] {
    return this.catalogDevices().filter((item) => item.type === 'printer' && item.isActive);
  }

  protected scaleDevices(): readonly BranchDevice[] {
    return this.catalogDevices().filter((item) => item.type === 'scale' && item.isActive);
  }

  protected scaleDescription(terminal: AdminTerminal): string {
    return terminal.devices?.scale ? `Balanza ${terminal.devices.scale.port}` : 'Sin balanza';
  }

  protected printerDescription(terminal: AdminTerminal): string {
    return terminal.devices?.printer
      ? `${terminal.devices.printer.kind === 'hasar' ? 'Hasar'
        : terminal.devices.printer.kind === 'escpos' ? 'Comandera térmica' : 'Texto'} ${terminal.devices.printer.port}`
      : 'Sin impresora';
  }

  protected saveTerminal(): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    const name = this.terminalForm.controls.name.value.trim();
    const editing = this.editingTerminal();
    if (!company || !branch || !name || this.terminalForm.invalid || this.terminalSaving()) {
      this.terminalForm.markAllAsTouched();
      return;
    }
    this.terminalSaving.set(true);
    this.actionError.set(null);
    const operation: Observable<ProvisionedTerminal | AdminTerminalUpdate> = editing
      ? this.terminalsClient.update(company.id, branch.id, editing.id, { name })
      : this.terminalsClient.create(company.id, branch.id, name);
    operation.subscribe({
      next: (result) => {
        if ('credential' in result) {
          this.terminals.set([...this.terminals(), { id: result.id, name: result.name,
            isActive: true, isHistorical: false, hasCredential: true,
            devices: { scale: null, printer: null } }]);
          if(!this.canActivateSaas)this.shownCredential.set(result.credential);
          this.updateBranchTerminalCount(branch.id, 1);
        } else {
          this.replaceTerminal(result);
        }
        this.terminalSaving.set(false);
        this.terminalEditorOpen.set(false);
        this.actionMessage.set(editing ? 'Caja actualizada.' : this.canActivateSaas ? 'Caja creada. Generá su código de activación para instalarla en otra PC.' :
          'Caja creada. Guardá la credencial ahora: no volverá a mostrarse.');
      },
      error: (error: HttpErrorResponse) => {
        this.terminalSaving.set(false);
        this.actionError.set(error.status === 409 ? 'El nombre de caja ya existe o la sucursal no está disponible.' :
          'No se pudo guardar la caja. Intentá de nuevo.');
      },
    });
  }

  protected toggleTerminal(terminal: AdminTerminal): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    if (!company || !branch || this.terminalActionId() || this.shownCredential()) return;
    this.pendingAction.set({ kind: 'terminal', terminal });
  }

  private executeTerminalToggle(terminal: AdminTerminal): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    if (!company || !branch || this.terminalActionId()) return;
    this.terminalActionId.set(terminal.id);
    this.actionError.set(null);
    this.terminalsClient.update(company.id, branch.id, terminal.id,
      { isActive: !terminal.isActive }).subscribe({
      next: (updated) => {
        this.replaceTerminal(updated);
        this.updateBranchTerminalCount(branch.id, updated.isActive ? 1 : -1);
        if (updated.newCredential && !this.canActivateSaas) this.shownCredential.set(updated.newCredential);
        this.terminalActionId.set(null);
        this.pendingAction.set(null);
        this.actionMessage.set(updated.isActive
          ? 'Caja reactivada con credencial nueva. Guardala ahora.' : 'Caja inactivada.');
      },
      error: (error: HttpErrorResponse) => {
        this.terminalActionId.set(null);
        this.pendingAction.set(null);
        this.actionError.set(error.error?.error?.code === 'TERMINAL_HAS_OPEN_OPERATIONS'
          ? 'La caja tiene una apertura activa o un ticket abierto. Resolvé ambos antes de inactivar.'
          : 'No se pudo cambiar el estado de la caja.');
      },
    });
  }

  protected rotateTerminal(terminal: AdminTerminal): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    if (!company || !branch || this.terminalActionId() || this.shownCredential()) return;
    this.pendingAction.set({ kind: 'rotate', terminal });
  }

  private executeTerminalRotation(terminal: AdminTerminal): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    if (!company || !branch || this.terminalActionId()) return;
    this.terminalActionId.set(terminal.id);
    this.actionError.set(null);
    this.terminalsClient.rotate(company.id, branch.id, terminal.id).subscribe({
      next: (result) => {
        this.shownCredential.set(result.credential);
        this.terminalActionId.set(null);
        this.pendingAction.set(null);
        this.actionMessage.set('Credencial rotada. Guardá la nueva ahora.');
      },
      error: (error: HttpErrorResponse) => {
        this.terminalActionId.set(null);
        this.pendingAction.set(null);
        this.actionError.set(error.error?.error?.code === 'TERMINAL_HAS_OPEN_OPERATIONS'
          ? 'Cerrá los tickets y la caja antes de rotar su credencial.'
          : 'No se pudo rotar la credencial.');
      },
    });
  }

  protected confirmAction(): void {
    const action = this.pendingAction();
    if (!action) return;
    switch (action.kind) {
      case 'branch': this.executeBranchToggle(action.branch); break;
      case 'terminal': this.executeTerminalToggle(action.terminal); break;
      case 'rotate': this.executeTerminalRotation(action.terminal); break;
      case 'activation': this.executeActivation(action.terminal); break;
    }
  }

  protected closeAction(): void {
    if (!this.branchActionId() && !this.terminalActionId())
      this.pendingAction.set(null);
  }

  protected actionTitle(action: OrganizationAction): string {
    if (action.kind === 'activation') return 'Generar código de activación';
    if (action.kind === 'rotate') return 'Rotar credencial de caja';
    const active = action.kind === 'branch' ? action.branch.isActive : action.terminal.isActive;
    return `${active ? 'Inactivar' : 'Activar'} ${action.kind === 'branch' ? 'sucursal' : 'caja'}`;
  }

  protected actionName(action: OrganizationAction): string {
    return action.kind === 'branch' ? action.branch.name : action.terminal.name;
  }

  protected actionWarning(action: OrganizationAction): string {
    switch (action.kind) {
      case 'branch': return action.branch.isActive ? 'No debe tener aperturas de caja ni tickets abiertos.' : '';
      case 'terminal': return action.terminal.isActive ? 'Su credencial y sesiones dejarán de funcionar.' :
        'Se emitirá una credencial nueva que deberás guardar.';
      case 'activation': return 'El código vence en 30 minutos y reemplaza los códigos pendientes. Al activarlo en la otra PC, la credencial y las sesiones anteriores dejarán de funcionar. La caja debe estar cerrada y sin tickets abiertos.';
      case 'rotate': return 'La credencial anterior y las sesiones de esta caja dejarán de funcionar.';
    }
  }

  private loadCompanies(): void {
    this.companiesLoading.set(true);
    this.companiesError.set(null);
    this.client.companies().subscribe({
      next: (companies) => {
        this.companies.set(companies);
        this.companiesLoading.set(false);
      },
      error: () => {
        this.companiesLoading.set(false);
        this.companiesError.set('No se pudieron cargar las empresas.');
      },
    });
  }

  private loadBranches(companyId: string): void {
    this.branchesLoading.set(true);
    this.branchesError.set(null);
    this.client.branches(companyId).subscribe({
      next: (branches) => {
        if (this.selectedCompany()?.id !== companyId) return;
        this.branches.set(branches);
        this.branchesLoading.set(false);
      },
      error: () => {
        this.branchesLoading.set(false);
        this.branchesError.set('No se pudieron cargar las sucursales.');
      },
    });
  }

  private loadTerminals(companyId: string, branchId: string): void {
    this.terminalsLoading.set(true);
    this.terminalsError.set(null);
    this.terminalsClient.list(companyId, branchId).subscribe({
      next: (result) => {
        if (this.selectedCompany()?.id !== companyId ||
            this.selectedTerminalBranch()?.id !== branchId) return;
        this.terminals.set(result);
        this.terminalsLoading.set(false);
      },
      error: () => {
        this.terminalsLoading.set(false);
        this.terminalsError.set('No se pudieron cargar las cajas de esta sucursal.');
      },
    });
  }

  private loadCatalog(): void {
    const company = this.selectedCompany();
    const branch = this.selectedTerminalBranch();
    if (!company || !branch) return;
    this.catalogLoading.set(true);
    this.catalogError.set(null);
    this.branchDevicesClient.list(company.id, branch.id).subscribe({
      next: (devices) => { this.catalogDevices.set(devices); this.catalogLoading.set(false); },
      error: () => {
        this.catalogLoading.set(false);
        this.catalogError.set('No se pudo cargar el catálogo de dispositivos.');
      },
    });
  }

  private replaceTerminal(terminal: AdminTerminal): void {
    this.terminals.set(this.terminals().map((item) => item.id === terminal.id ? terminal : item));
  }

  private updateBranchTerminalCount(branchId: string, delta: number): void {
    this.branches.set(this.branches().map((branch) => branch.id === branchId
      ? { ...branch, activeTerminalCount: branch.activeTerminalCount + delta }
      : branch));
    if (this.selectedTerminalBranch()?.id === branchId) {
      const updated = this.branches().find((branch) => branch.id === branchId);
      if (updated) this.selectedTerminalBranch.set(updated);
    }
  }

  private replaceCompany(company: AdminCompany): void {
    this.companies.set(this.companies().map((item) => item.id === company.id ? company : item));
    if (this.selectedCompany()?.id === company.id) this.selectedCompany.set(company);
  }

  private organizationError(error: HttpErrorResponse): string {
    const code = error.error?.error?.code;
    if (code === 'BRANCH_HAS_OPEN_OPERATIONS')
      return 'Hay cajas o tickets abiertos. Resolvelos antes de inactivar.';
    if (code === 'CURRENT_BRANCH_CANNOT_BE_INACTIVATED')
      return 'No se puede inactivar la sucursal de la sesión actual.';
    return 'No se pudo cambiar el estado. Intentá de nuevo.';
  }
}
