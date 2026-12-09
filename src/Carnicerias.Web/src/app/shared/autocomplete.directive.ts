import { DOCUMENT } from '@angular/common';
import {
  AfterViewInit,
  Directive,
  ElementRef,
  EventEmitter,
  HostBinding,
  HostListener,
  Input,
  OnChanges,
  OnDestroy,
  Output,
  Renderer2,
  SimpleChanges,
  inject,
} from '@angular/core';
let nextId = 0;
@Directive({ selector: 'input[appAutocomplete]' })
export class AutocompleteDirective<T> implements AfterViewInit, OnChanges, OnDestroy {
  @Input('appAutocomplete') options: readonly T[] = [];
  @Input() autocompleteFields: readonly string[] = ['name'];
  @Input() autocompleteLabel: ((option: T) => string) | null = null;
  @Input() autocompleteValueField = 'name';
  @Input() autocompleteValue: ((option: T) => string) | null = null;
  @Input() autocompleteLoading = false;
  @Input() autocompleteFilter = true;
  @Input() autocompleteMinLength = 1;
  @Input() autocompleteSelectOnEnter = true;
  @Output() readonly autocompleteSelected = new EventEmitter<T>();
  @Output() readonly autocompleteValueChange = new EventEmitter<string>();
  @Output() readonly autocompleteQuery = new EventEmitter<string>();
  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef);
  private readonly renderer = inject(Renderer2);
  private readonly document = inject(DOCUMENT);
  private readonly id = 'search-suggestions-' + ++nextId;
  private initialized = false;
  private open = false;
  private awaiting = false;
  private active = -1;
  private visible: readonly T[] = [];
  private popup: HTMLUListElement | null = null;
  private rows: HTMLLIElement[] = [];
  private optionListeners: (() => void)[] = [];
  private listeners: (() => void)[] = [];
  private timer: ReturnType<typeof setTimeout> | null = null;
  ngAfterViewInit(): void {
    this.initialized = true;
    const input = this.element.nativeElement;
    this.renderer.setAttribute(input, 'role', 'combobox');
    this.renderer.setAttribute(input, 'aria-autocomplete', 'list');
    this.renderer.setAttribute(input, 'aria-haspopup', 'listbox');
    this.renderer.setAttribute(input, 'aria-expanded', 'false');
    this.renderer.setAttribute(input, 'autocomplete', 'off');
    this.listeners.push(
      this.renderer.listen('window', 'resize', () => this.position()),
      this.renderer.listen('document', 'scroll', () => this.position(), { capture: true }),
    );
  }
  ngOnChanges(changes: SimpleChanges): void {
    if (!this.initialized) return;
    if (
      !this.autocompleteLoading &&
      !this.timer &&
      (changes['options'] || changes['autocompleteLoading'])
    )
      this.awaiting = false;
    if (this.open) this.render();
  }
  @HostListener('focus') focus(): void {
    if (this.element.nativeElement.value.trim().length >= this.autocompleteMinLength) {
      this.open = true;
      this.render();
    }
  }
  @HostListener('blur') blur(): void {
    this.close();
  }
  @HostListener('input') input(): void {
    this.active = -1;
    this.open = true;
    if (this.timer) clearTimeout(this.timer);
    this.awaiting = this.autocompleteQuery.observed;
    this.render();
    if (this.autocompleteQuery.observed)
      this.timer = setTimeout(() => {
        this.timer = null;
        this.autocompleteQuery.emit(this.element.nativeElement.value);
      }, 220);
  }
  @HostListener('keydown', ['$event']) key(event: KeyboardEvent): void {
    if (event.key === 'Tab') {
      this.close();
      return;
    }
    if (event.key === 'Escape' && this.open) {
      event.preventDefault();
      event.stopImmediatePropagation();
      this.close();
      return;
    }
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      if (!this.open) {
        this.open = true;
        this.render();
      }
      if (!this.visible.length) return;
      event.preventDefault();
      event.stopImmediatePropagation();
      this.activate(
        event.key === 'ArrowDown'
          ? Math.min(this.active + 1, this.visible.length - 1)
          : this.active < 0
            ? this.visible.length - 1
            : Math.max(0, this.active - 1),
      );
      return;
    }
    if (
      event.key === 'Enter' &&
      this.open &&
      this.visible.length &&
      (this.active >= 0 || this.autocompleteSelectOnEnter)
    ) {
      event.preventDefault();
      event.stopImmediatePropagation();
      this.choose(this.active >= 0 ? this.active : 0);
    }
  }
  private text(option: T): string {
    if (this.autocompleteLabel) return this.autocompleteLabel(option);
    if (typeof option === 'object' && option !== null) {
      const row = option as Record<string, unknown>;
      return this.autocompleteFields
        .map((field) => row[field])
        .filter((value) => value !== null && value !== undefined && value !== '')
        .map(String)
        .join(' · ');
    }
    return String(option);
  }
  private normalized(value: string): string {
    return value
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .toLocaleLowerCase('es-AR');
  }
  private render(): void {
    this.removePopup();
    const input = this.element.nativeElement,
      query = input.value.trim();
    if (!this.open || input.disabled || query.length < this.autocompleteMinLength) {
      this.visible = [];
      this.active = -1;
      this.renderer.setAttribute(input, 'aria-expanded', 'false');
      this.renderer.removeAttribute(input, 'aria-controls');
      this.renderer.removeAttribute(input, 'aria-activedescendant');
      return;
    }
    this.visible =
      this.awaiting || this.autocompleteLoading
        ? []
        : this.options.filter(
            (option) =>
              !this.autocompleteFilter ||
              this.normalized(this.text(option)).includes(this.normalized(query)),
          );
    if (this.active >= this.visible.length) this.active = -1;
    const list = this.renderer.createElement('ul') as HTMLUListElement;
    this.popup = list;
    this.renderer.setAttribute(list, 'id', this.id);
    this.renderer.setAttribute(list, 'role', 'listbox');
    this.renderer.setAttribute(list, 'aria-label', 'Sugerencias de búsqueda');
    this.renderer.addClass(list, 'app-autocomplete-list');
    const style = this.document.defaultView?.getComputedStyle(input);
    this.renderer.setStyle(
      list,
      'background',
      style?.backgroundColor && style.backgroundColor !== 'rgba(0, 0, 0, 0)'
        ? style.backgroundColor
        : '#fff',
    );
    this.renderer.setStyle(list, 'color', style?.color ?? '#192a28');
    for (const [index, option] of this.visible.entries()) {
      const row = this.renderer.createElement('li') as HTMLLIElement;
      this.rows.push(row);
      this.renderer.setAttribute(row, 'id', this.id + '-' + index);
      this.renderer.setAttribute(row, 'role', 'option');
      this.renderer.setAttribute(row, 'aria-selected', 'false');
      this.renderer.appendChild(row, this.renderer.createText(this.text(option)));
      this.optionListeners.push(
        this.renderer.listen(row, 'mousedown', (event: MouseEvent) => {
          event.preventDefault();
          event.stopPropagation();
          this.choose(index);
        }),
        this.renderer.listen(row, 'mousemove', () => this.activate(index)),
      );
      this.renderer.appendChild(list, row);
    }
    if (!this.visible.length) {
      const row = this.renderer.createElement('li');
      this.renderer.setAttribute(row, 'role', 'presentation');
      const status = this.renderer.createElement('span');
      this.renderer.setAttribute(status, 'role', 'status');
      this.renderer.appendChild(
        status,
        this.renderer.createText(
          this.awaiting || this.autocompleteLoading ? 'Buscando…' : 'Sin coincidencias',
        ),
      );
      this.renderer.appendChild(row, status);
      this.renderer.appendChild(list, row);
    }
    this.renderer.appendChild(input.parentElement, list);
    this.renderer.setAttribute(input, 'aria-controls', this.id);
    this.renderer.setAttribute(input, 'aria-expanded', 'true');
    this.position();
    if (this.active >= 0) this.activate(this.active);
  }
  private position(): void {
    if (!this.popup) return;
    const rect = this.element.nativeElement.getBoundingClientRect();
    const view = this.document.defaultView;
    const below = (view?.innerHeight ?? 800) - rect.bottom - 12;
    const above = rect.top - 12;
    const height = Math.min(300, Math.max(below, above, 80));
    this.renderer.setStyle(this.popup, 'left', Math.max(4, rect.left) + 'px');
    this.renderer.setStyle(this.popup, 'width', Math.max(rect.width, 180) + 'px');
    this.renderer.setStyle(this.popup, 'max-height', height + 'px');
    if (below < 140 && above > below) {
      this.renderer.setStyle(this.popup, 'top', 'auto');
      this.renderer.setStyle(
        this.popup,
        'bottom',
        Math.max(0, (view?.innerHeight ?? 800) - rect.top) + 'px',
      );
    } else {
      this.renderer.setStyle(this.popup, 'bottom', 'auto');
      this.renderer.setStyle(this.popup, 'top', rect.bottom + 'px');
    }
  }
  private activate(index: number): void {
    this.active = index;
    this.rows.forEach((row, i) => {
      this.renderer.setAttribute(row, 'aria-selected', String(i === index));
      this.renderer.setStyle(
        row,
        'background-color',
        i === index ? 'rgba(100,150,130,.22)' : 'transparent',
      );
    });
    const row = this.rows[index];
    if (row) {
      this.renderer.setAttribute(this.element.nativeElement, 'aria-activedescendant', row.id);
      row.scrollIntoView?.({ block: 'nearest' });
    }
  }
  private choose(index: number): void {
    const option = this.visible[index];
    if (option === undefined) return;
    const row =
      typeof option === 'object' && option !== null ? (option as Record<string, unknown>) : null;
    const value = this.autocompleteValue
      ? this.autocompleteValue(option)
      : row?.[this.autocompleteValueField] == null
        ? this.text(option)
        : String(row[this.autocompleteValueField]);
    this.element.nativeElement.value = value;
    if (this.timer) {
      clearTimeout(this.timer);
      this.timer = null;
    }
    this.close();
    this.autocompleteValueChange.emit(value);
    this.autocompleteSelected.emit(option);
  }
  private close(): void {
    this.open = false;
    this.active = -1;
    this.removePopup();
    this.renderer.setAttribute(this.element.nativeElement, 'aria-expanded', 'false');
    this.renderer.removeAttribute(this.element.nativeElement, 'aria-controls');
    this.renderer.removeAttribute(this.element.nativeElement, 'aria-activedescendant');
  }
  private removePopup(): void {
    this.optionListeners.forEach((dispose) => dispose());
    this.optionListeners = [];
    this.rows = [];
    if (this.popup) {
      this.renderer.removeChild(this.popup.parentNode, this.popup);
      this.popup = null;
    }
  }
  ngOnDestroy(): void {
    if (this.timer) clearTimeout(this.timer);
    this.close();
    this.listeners.forEach((dispose) => dispose());
  }
}
@Directive({ selector: '[appSearchGrid]' })
export class SearchGridDirective {
  @Input() appSearchGrid = '';
  @HostBinding('style.display') get display(): string | null {
    return this.appSearchGrid.trim() ? 'none' : null;
  }
}
