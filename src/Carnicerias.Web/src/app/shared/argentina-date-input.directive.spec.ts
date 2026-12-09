import { Component, signal, viewChildren } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ArgentinaDateInputDirective } from './argentina-date-input.directive';
@Component({
  imports: [ArgentinaDateInputDirective, ReactiveFormsModule],
  template: `<form>
    <label for="manual">Desde</label
    ><input
      id="manual"
      [appArgentinaDate]="date()"
      (appArgentinaDateChange)="date.set($event)"
    /><input id="reactive" appArgentinaDate [formControl]="control" /><button
      id="apply"
      type="button"
      (click)="apply()"
    >
      Buscar</button
    ><button id="cancel" type="button" (click)="canceled = canceled + 1">Cancelar</button>
  </form>`,
})
class Host {
  dateInputs = viewChildren(ArgentinaDateInputDirective);
  canceled = 0;
  apply() {
    if (this.dateInputs().some((input) => !input.validateAndReport())) return;
    this.applied++;
  }
  date = signal('2026-12-09');
  control = new FormControl('2026-12-31');
  applied = 0;
}
describe('Argentine date input', () => {
  function setup() {
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    return {
      fixture,
      host: fixture.nativeElement as HTMLElement,
      input: fixture.nativeElement.querySelector('#manual') as HTMLInputElement,
    };
  }
  it('shows an explicit day/month/year textbox independently of browser locale', () => {
    const { fixture, input } = setup();
    expect(input.type).toBe('text');
    expect(input.placeholder).toBe('dd/mm/aaaa');
    expect(input.value).toBe('09/12/2026');
    input.value = '10122026';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.componentInstance.date()).toBe('2026-12-10');
    fixture.destroy();
  });
  it('uses ISO values for reactive forms and rejects impossible dates', () => {
    const { fixture, host } = setup();
    const input = host.querySelector<HTMLInputElement>('#reactive')!;
    expect(input.value).toBe('31/12/2026');
    input.value = '29/02/2027';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.componentInstance.control.invalid).toBe(true);
    expect(input.getAttribute('aria-invalid')).toBe('true');
    input.value = '29/02/2028';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.componentInstance.control.value).toBe('2028-02-29');
    expect(fixture.componentInstance.control.valid).toBe(true);
    fixture.destroy();
  });
  it('opens a Spanish calendar, selects a day and keeps the model ISO', () => {
    const { fixture, host } = setup();
    host.querySelector<HTMLButtonElement>('[aria-label="Abrir calendario"]')!.click();
    expect(host.textContent).toContain('diciembre de 2026');
    host.querySelector<HTMLButtonElement>('[data-date="2026-12-15"]')!.click();
    expect(fixture.componentInstance.date()).toBe('2026-12-15');
    expect(host.querySelector('[role="dialog"]')).toBeNull();
    expect(host.querySelector<HTMLInputElement>('#manual')!.value).toBe('15/12/2026');
    fixture.destroy();
  });
  it('does not run a search with an invalid date and allows clearing it', () => {
    const { fixture, host, input } = setup();
    input.value = '31/02/2026';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    host.querySelector<HTMLButtonElement>('#apply')!.click();
    expect(fixture.componentInstance.applied).toBe(0);
    host.querySelector<HTMLButtonElement>('#cancel')!.click();
    expect(fixture.componentInstance.canceled).toBe(1);
    input.value = '';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.componentInstance.date()).toBe('');
    host.querySelector<HTMLButtonElement>('#apply')!.click();
    expect(fixture.componentInstance.applied).toBe(1);
    fixture.destroy();
  });
  it('keeps a keyboard target in the next month and closes with Escape from its header', () => {
    const { fixture, host } = setup();
    host.querySelector<HTMLButtonElement>('[aria-label="Abrir calendario"]')!.click();
    host.querySelector<HTMLButtonElement>('[aria-label="Mes siguiente"]')!.click();
    const day = host.querySelector<HTMLButtonElement>('[role="gridcell"][tabindex="0"]')!;
    expect(day).not.toBeNull();
    expect(day.dataset['date']).toBe('2027-01-01');
    host
      .querySelector<HTMLButtonElement>('[aria-label="Mes siguiente"]')!
      .dispatchEvent(
        new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }),
      );
    expect(host.querySelector('[role="dialog"]')).toBeNull();
    fixture.destroy();
  });
});
