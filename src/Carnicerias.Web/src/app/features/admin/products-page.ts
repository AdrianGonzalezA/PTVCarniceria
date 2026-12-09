import { AutocompleteDirective, SearchGridDirective } from '../../shared/autocomplete.directive';
import { CompanyBrand } from '../../core/company/company-brand';
import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AdminAreaTabs } from './admin-area-tabs';
import { AdminDetailDialog } from './admin-detail-dialog';
import { AdminExcelImportActions } from './admin-excel-import-actions';
import { AdminCategoryClient, AdminCategoryOption } from '../../core/admin/admin-category-client';
import {
  AdminProductCode,
  AdminProductCodeClient,
} from '../../core/admin/admin-product-code-client';
import {
  AdminCostHistory,
  AdminProduct,
  AdminProductClient,
  AdminProductPage,
  SaleMode,
} from '../../core/admin/admin-product-client';
import { CurrentSession, SessionClient } from '../../core/session/session-client';
import { parseLocalizedDecimal } from '../../shared/localized-decimal';
import { LocalizedDecimalInputDirective } from '../../shared/localized-decimal-input.directive';

@Component({
  selector: 'app-products-page',
  imports: [
    AutocompleteDirective,
    SearchGridDirective,
    CompanyBrand,
    RouterLink,
    AdminAreaTabs,
    AdminDetailDialog,
    AdminExcelImportActions,
    ReactiveFormsModule,
    DatePipe,
    DecimalPipe,
    LocalizedDecimalInputDirective,
  ],
  templateUrl: './products-page.html',
  styleUrls: ['./admin-page.scss', './categories-page.scss', './products-page.scss'],
})
export class ProductsPage implements OnInit {
  private readonly productsClient = inject(AdminProductClient);
  private readonly categoriesClient = inject(AdminCategoryClient);
  private readonly codesClient = inject(AdminProductCodeClient);
  private readonly sessions = inject(SessionClient);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly editorForm = this.formBuilder.nonNullable.group({
    categoryId: ['', Validators.required],
    code: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(80)]],
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
    unit: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(24)]],
    saleMode: ['weight' as SaleMode, Validators.required],
    cost: ['', Validators.pattern(/^\d{1,10}(?:[,.]\d{1,2})?$/)],
    allowSaleWithoutStock: [true],
    anatomicalGroup: ['', Validators.maxLength(120)],
    scalePlu: ['', Validators.pattern(/^\d{0,8}$/)],
  });
  protected readonly session = signal<CurrentSession | null>(null);
  protected readonly categories = signal<readonly AdminCategoryOption[]>([]);
  protected readonly anatomicalGroups = signal<readonly string[]>([]);
  protected readonly categoriesLoading = signal(true);
  protected readonly categoriesError = signal<string | null>(null);
  protected readonly pageData = signal<AdminProductPage | null>(null);
  protected readonly searchDraft = signal('');
  protected readonly appliedSearch = signal('');
  protected readonly categoryFilter = signal('');
  protected readonly statusFilter = signal('');
  protected readonly anatomicalGroupFilter = signal('');
  protected readonly isLoading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly editorOpen = signal(false);
  protected readonly editingProduct = signal<AdminProduct | null>(null);
  protected readonly isSaving = signal(false);
  protected readonly actionId = signal<string | null>(null);
  protected readonly pendingProduct = signal<AdminProduct | null>(null);
  protected readonly actionMessage = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly alternateCodes = signal<readonly AdminProductCode[]>([]);
  protected readonly codeFactors = signal<Record<string, string>>({});
  protected readonly alternateDraft = signal('');
  protected readonly codeKind = signal<'saleAlternative' | 'purchasePackage'>('saleAlternative');
  protected readonly packageFactor = signal('');
  protected readonly codesLoading = signal(false);
  protected readonly codeSaving = signal(false);
  protected readonly codeAction = signal<string | null>(null);
  protected readonly codesError = signal<string | null>(null);
  protected readonly costHistoryOpen = signal(false);
  protected readonly costHistoryRows = signal<readonly AdminCostHistory[]>([]);
  protected readonly costHistoryLoading = signal(false);
  protected readonly costHistoryError = signal<string | null>(null);
  protected readonly editorCategories = computed(() => {
    const options = this.categories();
    const editing = this.editingProduct();
    return editing && !options.some((category) => category.id === editing.categoryId)
      ? [...options, { id: editing.categoryId, name: `${editing.categoryName} (inactiva)` }]
      : options;
  });
  protected readonly firstItem = computed(() => {
    const page = this.pageData();
    return !page || page.totalItems === 0 ? 0 : (page.page - 1) * page.pageSize + 1;
  });
  protected readonly lastItem = computed(() => {
    const page = this.pageData();
    return page ? Math.min(page.page * page.pageSize, page.totalItems) : 0;
  });

  ngOnInit(): void {
    this.sessions.current().subscribe({
      next: (session) => {
        if (!session.context?.permissions.includes('catalog.manage')) {
          void this.router.navigateByUrl('/');
          return;
        }
        this.session.set(session);
        this.loadCategories();
        this.loadAnatomicalGroups();
        this.load(1);
      },
      error: () => void this.router.navigateByUrl('/'),
    });
  }

  protected updateSearch(event: Event): void {
    this.searchDraft.set((event.target as HTMLInputElement).value.slice(0, 100));
  }

  protected updateCategoryFilter(event: Event): void {
    this.categoryFilter.set((event.target as HTMLSelectElement).value);
  }

  protected updateStatusFilter(event: Event): void {
    this.statusFilter.set((event.target as HTMLSelectElement).value);
  }

  protected updateAnatomicalGroupFilter(event: Event): void {
    this.anatomicalGroupFilter.set((event.target as HTMLSelectElement).value);
  }

  protected search(): void {
    this.appliedSearch.set(this.searchDraft().trim());
    this.load(1);
  }

  protected goToPage(page: number): void {
    const data = this.pageData();
    if (!data || page < 1 || page > data.totalPages || this.isLoading()) return;
    this.load(page);
  }

  protected startCreate(): void {
    if (this.categoriesLoading()) return;
    if (this.categories().length === 0) {
      this.actionError.set('Primero creá una categoría activa.');
      return;
    }
    this.editingProduct.set(null);
    this.alternateCodes.set([]);
    this.editorForm.reset({
      categoryId: this.categories()[0].id,
      code: '',
      name: '',
      unit: 'kg',
      saleMode: 'weight',
      cost: '',
      allowSaleWithoutStock: true,
      anatomicalGroup: '',
      scalePlu: '',
    });
    this.actionError.set(null);
    this.actionMessage.set(null);
    this.editorOpen.set(true);
  }

  protected startEdit(product: AdminProduct): void {
    this.editingProduct.set(product);
    this.editorForm.reset({
      categoryId: product.categoryId,
      code: product.code,
      name: product.name,
      unit: product.unit,
      saleMode: product.saleMode,
      cost: product.cost?.toFixed(2) ?? '',
      allowSaleWithoutStock: product.allowSaleWithoutStock,
      anatomicalGroup: product.anatomicalGroup ?? '',
      scalePlu: product.scalePlu ?? '',
    });
    this.actionError.set(null);
    this.actionMessage.set(null);
    this.editorOpen.set(true);
    this.alternateDraft.set('');
    this.codeKind.set('saleAlternative');
    this.packageFactor.set('');
    this.loadCodes(product.id);
  }

  protected cancelEdit(): void {
    if (this.isSaving() || this.codeSaving()) return;
    this.costHistoryOpen.set(false);
    this.editorOpen.set(false);
    this.editingProduct.set(null);
  }

  protected showCostHistory(): void {
    const product = this.editingProduct();
    if (!product) return;
    this.costHistoryRows.set([]);
    this.costHistoryError.set(null);
    this.costHistoryLoading.set(true);
    this.costHistoryOpen.set(true);
    this.productsClient.costHistory(product.id).subscribe({
      next: (rows) => {
        if (this.editingProduct()?.id !== product.id || !this.costHistoryOpen()) return;
        this.costHistoryRows.set(rows);
        this.costHistoryLoading.set(false);
      },
      error: () => {
        this.costHistoryLoading.set(false);
        this.costHistoryError.set('No se pudo cargar el historial de costos.');
      },
    });
  }

  protected closeCostHistory(): void {
    this.costHistoryOpen.set(false);
  }

  protected save(): void {
    const values = this.editorForm.getRawValue();
    const cost = values.cost.trim() === '' ? null : (parseLocalizedDecimal(values.cost, 2) ?? NaN);
    const editing = this.editingProduct();
    if (
      this.editorForm.invalid ||
      (cost !== null && (!Number.isFinite(cost) || cost <= 0)) ||
      (editing?.cost != null && cost === null) ||
      this.isSaving() ||
      this.codeSaving()
    ) {
      this.editorForm.markAllAsTouched();
      if (cost !== null && cost <= 0) this.actionError.set('Ingresá un costo mayor que cero.');
      if (editing?.cost != null && cost === null)
        this.actionError.set('Conservá el costo ya informado; no se puede borrar su vigencia.');
      return;
    }
    this.isSaving.set(true);
    this.actionError.set(null);
    this.actionMessage.set(null);
    const details = {
      categoryId: values.categoryId,
      name: values.name.trim(),
      unit: values.unit.trim(),
      saleMode: values.saleMode,
      allowSaleWithoutStock: values.allowSaleWithoutStock,
      anatomicalGroup: values.anatomicalGroup.trim(),
      ...(values.scalePlu.trim() !== (editing?.scalePlu ?? '')
        ? { scalePlu: values.scalePlu.trim() }
        : {}),
      ...(cost === null ? {} : { cost }),
    };
    const operation = editing
      ? this.productsClient.update(editing.id, details)
      : this.productsClient.create({ ...details, code: values.code.trim(), cost });
    operation.subscribe({
      next: (product) => {
        this.isSaving.set(false);
        this.editorOpen.set(false);
        this.editingProduct.set(null);
        this.actionMessage.set(
          editing ? 'Artículo actualizado.' : 'Artículo creado sin precio ni stock.',
        );
        if (editing) this.replaceProduct(product);
        else this.load(1);
        if (
          product.anatomicalGroup &&
          !this.anatomicalGroups().some(
            (group) => group.toUpperCase() === product.anatomicalGroup!.toUpperCase(),
          )
        )
          this.anatomicalGroups.update((groups) =>
            [...groups, product.anatomicalGroup!].sort((left, right) =>
              left.localeCompare(right, 'es-AR'),
            ),
          );
      },
      error: (error: HttpErrorResponse) => {
        this.isSaving.set(false);
        this.actionError.set(this.actionErrorMessage(error));
      },
    });
  }

  protected toggleActive(product: AdminProduct): void {
    if (this.actionId() || this.isSaving()) return;
    this.pendingProduct.set(product);
  }

  protected confirmToggle(): void {
    const product = this.pendingProduct();
    if (!product || this.actionId() || this.isSaving()) return;
    this.actionId.set(product.id);
    this.actionError.set(null);
    this.actionMessage.set(null);
    this.productsClient.update(product.id, { isActive: !product.isActive }).subscribe({
      next: (updated) => {
        this.replaceProduct(updated);
        this.actionId.set(null);
        this.pendingProduct.set(null);
        this.actionMessage.set(updated.isActive ? 'Artículo activado.' : 'Artículo inactivado.');
      },
      error: (error: HttpErrorResponse) => {
        this.actionId.set(null);
        this.actionError.set(this.actionErrorMessage(error));
      },
    });
  }

  protected closeAction(): void {
    if (!this.actionId()) this.pendingProduct.set(null);
  }

  protected updateAlternateDraft(event: Event): void {
    this.alternateDraft.set((event.target as HTMLInputElement).value.slice(0, 80));
  }

  protected updateCodeKind(event: Event): void {
    this.codeKind.set(
      (event.target as HTMLSelectElement).value as 'saleAlternative' | 'purchasePackage',
    );
    this.packageFactor.set('');
  }

  protected updatePackageFactor(event: Event): void {
    this.packageFactor.set((event.target as HTMLInputElement).value);
  }

  protected validPackageFactor(): boolean {
    const value = Number(this.packageFactor());
    return Number.isInteger(value) && value >= 2 && value <= 100_000;
  }

  protected addCode(): void {
    const product = this.editingProduct();
    const code = this.alternateDraft().trim();
    if (!product || this.codeSaving() || !code) return;
    const kind = this.codeKind();
    if (kind === 'purchasePackage' && (product.saleMode !== 'unit' || !this.validPackageFactor()))
      return;
    this.codeSaving.set(true);
    this.codesError.set(null);
    this.codesClient
      .create(
        product.id,
        code,
        kind,
        kind === 'purchasePackage' ? Number(this.packageFactor()) : undefined,
      )
      .subscribe({
        next: (created) => {
          const codes = [...this.alternateCodes(), created];
          this.alternateCodes.set(codes);
          if (created.kind === 'purchasePackage' && created.unitsPerPackage)
            this.codeFactors.update((values) => ({
              ...values,
              [created.code]: String(created.unitsPerPackage),
            }));
          this.updateCodeCount(product, codes);
          this.alternateDraft.set('');
          this.packageFactor.set('');
          this.codeSaving.set(false);
          this.actionMessage.set(
            kind === 'purchasePackage'
              ? 'Código de bulto agregado.'
              : 'Código alternativo agregado.',
          );
        },
        error: (error: HttpErrorResponse) => {
          this.codeSaving.set(false);
          this.codesError.set(
            error.status === 409
              ? 'Ese código ya está reservado por otro artículo o código alternativo.'
              : 'No se pudo agregar el código. Intentá de nuevo.',
          );
        },
      });
  }

  protected toggleCode(code: AdminProductCode): void {
    const product = this.editingProduct();
    if (!product || this.codeSaving()) return;
    if (
      code.isActive &&
      !window.confirm(
        code.kind === 'purchasePackage'
          ? '¿Inactivar este código de bulto para nuevas recepciones?'
          : '¿Inactivar este código alternativo para la búsqueda en caja?',
      )
    )
      return;
    this.codeSaving.set(true);
    this.codeAction.set(code.code);
    this.codesError.set(null);
    this.codesClient.changeState(product.id, code.code, !code.isActive).subscribe({
      next: (updated) => {
        const codes = this.alternateCodes().map((item) =>
          item.code === updated.code ? updated : item,
        );
        this.alternateCodes.set(codes);
        this.updateCodeCount(product, codes);
        this.codeSaving.set(false);
        this.codeAction.set(null);
        this.actionMessage.set(
          updated.isActive ? 'Código alternativo activado.' : 'Código alternativo inactivado.',
        );
      },
      error: () => {
        this.codeSaving.set(false);
        this.codeAction.set(null);
        this.codesError.set('No se pudo cambiar el estado del código. Intentá de nuevo.');
      },
    });
  }

  protected updateCodeFactor(code: string, event: Event): void {
    this.codeFactors.update((values) => ({
      ...values,
      [code]: (event.target as HTMLInputElement).value,
    }));
  }

  protected saveCodeFactor(code: AdminProductCode): void {
    const product = this.editingProduct();
    const factor = Number(this.codeFactors()[code.code]);
    if (
      !product ||
      code.kind !== 'purchasePackage' ||
      this.codeSaving() ||
      !Number.isInteger(factor) ||
      factor < 2 ||
      factor > 100_000
    ) {
      this.codesError.set('Ingresá un factor entero entre 2 y 100.000.');
      return;
    }
    this.codeSaving.set(true);
    this.codesError.set(null);
    this.codesClient.changeFactor(product.id, code.code, factor).subscribe({
      next: (updated) => {
        this.alternateCodes.update((codes) =>
          codes.map((item) => (item.code === updated.code ? updated : item)),
        );
        this.codeSaving.set(false);
        this.actionMessage.set(
          'Factor actualizado. Las recepciones previas conservan el factor capturado.',
        );
      },
      error: () => {
        this.codeSaving.set(false);
        this.codesError.set('No se pudo actualizar el factor del bulto.');
      },
    });
  }

  private searchRevision = 0;

  protected load(page: number): void {
    const revision = ++this.searchRevision;
    this.isLoading.set(true);
    this.loadError.set(null);
    this.productsClient
      .list(
        page,
        this.appliedSearch(),
        this.categoryFilter(),
        this.statusFilter(),
        this.anatomicalGroupFilter(),
      )
      .subscribe({
        next: (result) => {
          if (revision !== this.searchRevision) return;
          this.pageData.set(result);
          this.isLoading.set(false);
        },
        error: (error: HttpErrorResponse) => {
          if (revision !== this.searchRevision) return;
          this.isLoading.set(false);
          if (error.status === 401 || error.status === 403) {
            void this.router.navigateByUrl('/');
            return;
          }
          this.loadError.set('No se pudieron cargar los artículos. Intentá de nuevo.');
        },
      });
  }

  private loadCategories(): void {
    this.categoriesLoading.set(true);
    this.categoriesError.set(null);
    this.categoriesClient.options().subscribe({
      next: (options) => {
        this.categories.set(options);
        this.categoriesLoading.set(false);
      },
      error: () => {
        this.categoriesLoading.set(false);
        this.categoriesError.set('No se pudieron cargar las categorías para editar artículos.');
      },
    });
  }

  private loadAnatomicalGroups(): void {
    this.productsClient.anatomicalGroups().subscribe({
      next: (groups) => this.anatomicalGroups.set(groups),
      error: () => this.anatomicalGroups.set([]),
    });
  }

  private loadCodes(productId: string): void {
    this.codesLoading.set(true);
    this.codesError.set(null);
    this.codesClient.list(productId).subscribe({
      next: (codes) => {
        if (this.editingProduct()?.id !== productId) return;
        this.alternateCodes.set(codes);
        this.codeFactors.set(
          Object.fromEntries(
            codes
              .filter((code) => code.kind === 'purchasePackage')
              .map((code) => [code.code, String(code.unitsPerPackage ?? '')]),
          ),
        );
        this.codesLoading.set(false);
      },
      error: () => {
        if (this.editingProduct()?.id !== productId) return;
        this.codesLoading.set(false);
        this.codesError.set('No se pudieron cargar los códigos alternativos.');
      },
    });
  }

  private updateCodeCount(product: AdminProduct, codes: readonly AdminProductCode[]): void {
    const updated = {
      ...product,
      alternateCodeCount: codes.filter((code) => code.isActive && code.kind !== 'purchasePackage')
        .length,
    };
    this.editingProduct.set(updated);
    this.replaceProduct(updated);
  }

  private replaceProduct(product: AdminProduct): void {
    const page = this.pageData();
    if (page)
      this.pageData.set({
        ...page,
        items: page.items.map((item) => (item.id === product.id ? product : item)),
      });
  }

  private actionErrorMessage(error: HttpErrorResponse): string {
    const code = error.error?.error?.code;
    if (code === 'PRODUCT_QUANTITY_HISTORY_EXISTS')
      return 'No se puede cambiar la unidad o modalidad: el artículo ya tiene stock o tickets.';
    if (code === 'CATEGORY_NOT_ACTIVE') return 'Elegí una categoría activa.';
    if (code === 'SCALE_PLU_ALREADY_EXISTS')
      return 'Ese PLU de balanza ya pertenece a otro artículo.';
    if (code === 'COST_NOT_YET_EFFECTIVE' || code === 'COST_HISTORY_MISSING')
      return 'No se pudo abrir una nueva vigencia de costo. Actualizá la pantalla y reintentá.';
    if (error.status === 409)
      return 'El código ya existe o el cambio entra en conflicto con el catálogo.';
    if (error.status === 400) return 'Revisá los datos del artículo.';
    if (error.status === 401 || error.status === 403)
      return 'La sesión no tiene permiso para editar artículos.';
    return 'No se pudo guardar el artículo. Intentá de nuevo.';
  }
}
