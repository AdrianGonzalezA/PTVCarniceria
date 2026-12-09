export function parseArgentinaDate(value: string): string | null {
  let text = value.trim();
  if (!text) return '';
  if (/^\d{8}$/.test(text))
    text = text.slice(0, 2) + '/' + text.slice(2, 4) + '/' + text.slice(4);
  const match = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(text);
  const iso = match
    ? match[3] +
      '-' +
      match[2].padStart(2, '0') +
      '-' +
      match[1].padStart(2, '0')
    : /^\d{4}-\d{2}-\d{2}$/.test(text)
      ? text
      : null;
  if (!iso || iso < '0001-01-01') return null;
  const d = new Date(iso + 'T00:00:00Z');
  return Number.isFinite(d.getTime()) && d.toISOString().slice(0, 10) === iso
    ? iso
    : null;
}
export function displayArgentinaDate(iso: string): string {
  return iso
    ? iso.slice(8, 10) + '/' + iso.slice(5, 7) + '/' + iso.slice(0, 4)
    : '';
}
const isoDay = (date: Date) => date.toISOString().slice(0, 10);
function today(): string {
  const parts = new Intl.DateTimeFormat('es-AR', {
    timeZone: 'America/Argentina/Buenos_Aires',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date());
  return ['year', 'month', 'day']
    .map((k) => parts.find((p) => p.type === k)!.value)
    .join('-');
}
export class ArgentinaDateInput {
  private readonly doc: Document;
  private readonly originalParent: Node;
  private readonly wrapper: HTMLDivElement;
  private readonly toggle: HTMLButtonElement;
  private popup: HTMLDivElement | null = null;
  private readonly listeners: (() => void)[] = [];
  private readonly observer: MutationObserver | null;
  private model = '';
  private month = '';
  private invalidText = false;
  private readonly invalidBefore: string | null;
  constructor(
    private readonly input: HTMLInputElement,
    private readonly changed: (iso: string) => void,
    private readonly touched: () => void,
    private readonly validityChanged: () => void,
  ) {
    this.doc = input.ownerDocument;
    this.originalParent = input.parentNode!;
    this.invalidBefore = input.getAttribute('aria-invalid');
    this.wrapper = this.doc.createElement('div');
    this.wrapper.className = 'argentina-date-control';
    this.originalParent.insertBefore(this.wrapper, input);
    this.wrapper.appendChild(input);
    input.type = 'text';
    input.inputMode = 'numeric';
    input.placeholder = 'dd/mm/aaaa';
    input.maxLength = 10;
    input.setAttribute('autocomplete', 'off');
    input.classList.add('argentina-date-input');
    this.toggle = this.button('▦', 'Abrir calendario', () =>
      this.popup ? this.close() : this.open(),
    );
    this.toggle.className = 'argentina-date-toggle';
    this.toggle.setAttribute('aria-haspopup', 'dialog');
    this.toggle.setAttribute('aria-expanded', 'false');
    this.wrapper.appendChild(this.toggle);
    this.listen(input, 'input', () => this.read());
    this.listen(input, 'change', () => this.read());
    this.listen(input, 'blur', () => {
      this.read();
      if (!this.invalidText) input.value = displayArgentinaDate(this.model);
      this.touched();
    });
    this.listen(input, 'keydown', (event) => {
      const e = event as KeyboardEvent;
      if (e.key === 'ArrowDown' && e.altKey) {
        e.preventDefault();
        this.open();
      }
      if (e.key === 'Escape' && this.popup) {
        e.preventDefault();
        e.stopPropagation();
        this.close();
      }
    });
    const form = input.closest('form');
    if (form)
      this.listen(
        form,
        'submit',
        (event) => {
          if (!this.validateAndReport()) {
            event.preventDefault();
            event.stopImmediatePropagation();
          }
        },
        true,
      );
    this.listen(this.doc, 'pointerdown', (e) => {
      if (!this.wrapper.contains(e.target as Node)) this.close();
    });
    this.listen(this.doc, 'scroll', () => this.position(), true);
    if (this.doc.defaultView)
      this.listen(this.doc.defaultView, 'resize', () => this.position());
    const Observer = this.doc.defaultView?.MutationObserver;
    this.observer = Observer
      ? new Observer(() => {
          this.syncDisabled();
          this.check();
        })
      : null;
    this.observer?.observe(input, {
      attributes: true,
      attributeFilter: ['disabled', 'readonly', 'min', 'max'],
    });
    this.syncDisabled();
  }
  private listen(
    target: EventTarget,
    event: string,
    handler: EventListener,
    capture = false,
  ): void {
    target.addEventListener(event, handler, capture);
    this.listeners.push(() =>
      target.removeEventListener(event, handler, capture),
    );
  }
  private button(
    text: string,
    label: string,
    click: () => void,
  ): HTMLButtonElement {
    const button = this.doc.createElement('button');
    button.type = 'button';
    button.textContent = text;
    button.setAttribute('aria-label', label);
    button.addEventListener('click', click);
    return button;
  }
  writeValue(value: string): void {
    this.model = parseArgentinaDate(value) ?? '';
    this.input.value = displayArgentinaDate(this.model);
    this.check();
  }
  setDisabled(disabled: boolean): void {
    this.input.disabled = disabled;
    this.syncDisabled();
  }
  get invalid(): boolean {
    return this.invalidText;
  }
  validateAndReport(): boolean {
    this.check();
    if (this.invalidText) {
      this.input.focus();
      this.input.reportValidity();
    }
    return !this.invalidText;
  }
  private syncDisabled(): void {
    this.toggle.disabled = this.input.disabled || this.input.readOnly;
    if (this.toggle.disabled) this.close();
  }
  private check(): string | null {
    const iso = parseArgentinaDate(this.input.value);
    const min = this.input.getAttribute('min'),
      max = this.input.getAttribute('max');
    this.invalidText =
      iso === null || (!!iso && !!((min && iso < min) || (max && iso > max)));
    this.input.setCustomValidity(
      this.invalidText
        ? 'Ingresá una fecha válida en formato día/mes/año (dd/mm/aaaa).'
        : '',
    );
    if (this.invalidText) this.input.setAttribute('aria-invalid', 'true');
    else this.input.removeAttribute('aria-invalid');
    this.validityChanged();
    return this.invalidText ? null : iso;
  }
  private read(): void {
    const iso = this.check();
    if (iso && /^\d{8}$/.test(this.input.value))
      this.input.value = displayArgentinaDate(iso);
    if (iso !== null && iso !== this.model) {
      this.model = iso;
      this.changed(iso);
    }
  }
  private open(): void {
    if (this.input.disabled || this.input.readOnly) return;
    this.month =
      (parseArgentinaDate(this.input.value) || this.model || today()).slice(
        0,
        7,
      ) + '-01';
    this.popup = this.doc.createElement('div');
    this.popup.className = 'argentina-date-calendar';
    this.popup.setAttribute('role', 'dialog');
    this.popup.setAttribute('aria-label', 'Elegir fecha');
    this.popup.addEventListener('keydown', (event) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        event.stopPropagation();
        this.close();
        this.input.focus();
      }
    });
    this.wrapper.appendChild(this.popup);
    this.toggle.setAttribute('aria-expanded', 'true');
    this.render();
    this.focusDay(this.model || today());
  }
  private focusDay(iso: string): void {
    const target =
      this.popup?.querySelector<HTMLButtonElement>(
        '[data-date="' + iso + '"]',
      ) ?? this.popup?.querySelector<HTMLButtonElement>('[data-date]');
    target?.focus();
  }
  private moveMonth(delta: number): void {
    const date = new Date(this.month + 'T00:00:00Z');
    date.setUTCMonth(date.getUTCMonth() + delta);
    if (date.getUTCFullYear() < 1 || date.getUTCFullYear() > 9999) return;
    this.month = isoDay(date);
    this.render();
    this.popup
      ?.querySelector<HTMLButtonElement>(
        delta < 0
          ? '[aria-label="Mes anterior"]'
          : '[aria-label="Mes siguiente"]',
      )
      ?.focus();
  }
  private render(): void {
    const popup = this.popup;
    if (!popup) return;
    popup.replaceChildren();
    const header = this.doc.createElement('div');
    header.className = 'argentina-date-calendar-heading';
    header.appendChild(
      this.button('‹', 'Mes anterior', () => this.moveMonth(-1)),
    );
    const title = this.doc.createElement('strong');
    title.textContent = new Intl.DateTimeFormat('es-AR', {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(new Date(this.month + 'T00:00:00Z'));
    title.setAttribute('aria-live', 'polite');
    header.appendChild(title);
    header.appendChild(
      this.button('›', 'Mes siguiente', () => this.moveMonth(1)),
    );
    popup.appendChild(header);
    const grid = this.doc.createElement('div');
    grid.className = 'argentina-date-days';
    grid.setAttribute('role', 'grid');
    for (const day of ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom']) {
      const cell = this.doc.createElement('span');
      cell.textContent = day;
      cell.setAttribute('role', 'columnheader');
      grid.appendChild(cell);
    }
    const start = new Date(this.month + 'T00:00:00Z');
    for (let i = 0; i < (start.getUTCDay() + 6) % 7; i++)
      grid.appendChild(this.doc.createElement('span'));
    const month = start.getUTCMonth();
    while (start.getUTCMonth() === month) {
      const date = isoDay(start);
      const day = this.button(
        String(start.getUTCDate()),
        displayArgentinaDate(date),
        () => {
          this.model = date;
          this.input.value = displayArgentinaDate(date);
          this.check();
          this.changed(date);
          this.touched();
          this.close();
          this.input.focus();
        },
      );
      day.dataset['date'] = date;
      day.setAttribute('role', 'gridcell');
      day.setAttribute('aria-selected', String(date === this.model));
      day.tabIndex =
        date ===
        ((this.model || today()).slice(0, 7) === this.month.slice(0, 7)
          ? this.model || today()
          : this.month)
          ? 0
          : -1;
      const min = this.input.getAttribute('min'),
        max = this.input.getAttribute('max');
      day.disabled = !!((min && date < min) || (max && date > max));
      day.addEventListener('keydown', (event) => {
        if (event.key === 'Escape') {
          event.preventDefault();
          event.stopPropagation();
          this.close();
          this.input.focus();
          return;
        }
        const delta = (
          { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 } as Record<
            string,
            number
          >
        )[event.key];
        if (delta) {
          event.preventDefault();
          event.stopPropagation();
          const next = new Date(date + 'T00:00:00Z');
          next.setUTCDate(next.getUTCDate() + delta);
          if (next.getUTCFullYear() < 1 || next.getUTCFullYear() > 9999) return;
          const iso = isoDay(next);
          if (iso.slice(0, 7) !== this.month.slice(0, 7)) {
            this.month = iso.slice(0, 7) + '-01';
            this.render();
          }
          this.focusDay(iso);
        }
      });
      grid.appendChild(day);
      start.setUTCDate(start.getUTCDate() + 1);
    }
    popup.appendChild(grid);
    const footer = this.doc.createElement('div');
    footer.className = 'argentina-date-calendar-footer';
    footer.appendChild(
      this.button('Hoy', 'Mostrar fecha de hoy', () => {
        const iso = today();
        this.month = iso.slice(0, 7) + '-01';
        this.render();
        this.focusDay(iso);
      }),
    );
    footer.appendChild(
      this.button('Cerrar', 'Cerrar calendario', () => {
        this.close();
        this.input.focus();
      }),
    );
    popup.appendChild(footer);
    this.position();
  }
  private position(): void {
    if (!this.popup) return;
    const rect = this.input.getBoundingClientRect(),
      view = this.doc.defaultView;
    const width = Math.min(280, (view?.innerWidth ?? 1024) - 16),
      height = this.popup.getBoundingClientRect().height || 340;
    let top = rect.bottom + 4;
    if ((view?.innerHeight ?? 800) - top < height && rect.top > height)
      top = rect.top - height - 4;
    Object.assign(this.popup.style, {
      width: width + 'px',
      left:
        Math.max(
          8,
          Math.min(rect.left, (view?.innerWidth ?? 1024) - width - 8),
        ) + 'px',
      top: Math.max(8, top) + 'px',
      maxHeight:
        Math.max(80, (view?.innerHeight ?? 800) - Math.max(8, top) - 8) + 'px',
    });
  }
  private close(): void {
    this.popup?.remove();
    this.popup = null;
    this.toggle.setAttribute('aria-expanded', 'false');
  }
  destroy(): void {
    this.close();
    this.observer?.disconnect();
    this.listeners.forEach((dispose) => dispose());
    this.input.setCustomValidity('');
    if (this.invalidBefore === null) this.input.removeAttribute('aria-invalid');
    else this.input.setAttribute('aria-invalid', this.invalidBefore);
    if (this.wrapper.parentNode) {
      this.wrapper.parentNode.insertBefore(this.input, this.wrapper);
      this.wrapper.remove();
    }
  }
}
