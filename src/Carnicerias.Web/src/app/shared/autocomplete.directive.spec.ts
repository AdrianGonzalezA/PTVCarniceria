import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AutocompleteDirective } from './autocomplete.directive';
interface Item {
  id: string;
  code: string;
  name: string;
}
@Component({
  imports: [AutocompleteDirective],
  template: `<label for="test-search">Buscar artículo</label
    ><input
      id="test-search" (keydown.enter)="submits=submits+1"
      [appAutocomplete]="items()"
      [autocompleteFields]="['code', 'name']"
      (autocompleteSelected)="selected = $event"
      [autocompleteSelectOnEnter]="selectOnEnter()"
    />`,
})
class Host {
  submits=0;
  query = '';
  selectOnEnter = signal(true);
  items = signal<Item[]>([
    { id: '1', code: '001', name: 'Asado' },
    { id: '2', code: '002', name: 'Aguja' },
  ]);
  selected: Item | null = null;
}
describe('AutocompleteDirective', () => {
  function setup() {
    TestBed.configureTestingModule({ imports: [Host] });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    input.focus();
    input.value = 'A';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    return { fixture, input };
  }
  it('suggests under the textbox and selects with arrows and Enter', () => {
    const { fixture, input } = setup();
    expect(input.getAttribute('role')).toBe('combobox');
    expect(input.getAttribute('aria-expanded')).toBe('true');
    expect(fixture.nativeElement.querySelectorAll('[role="option"]').length).toBe(2);
    input.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true, cancelable: true }),
    );
    expect(input.getAttribute('aria-activedescendant')).toBeTruthy();
    input.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
    );
    expect(fixture.componentInstance.selected?.id).toBe('1');
    expect(input.value).toContain('Asado');
    expect(input.getAttribute('aria-expanded')).toBe('false');
    fixture.destroy();
  });
  it('does not select stale options after clearing the textbox', () => {
    const { fixture, input } = setup();
    input.value = '';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    input.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
    );
    expect(fixture.componentInstance.selected).toBeNull();
    expect(input.getAttribute('aria-expanded')).toBe('false');
    fixture.destroy();
  });
  it('keeps barcode Enter available until an option is highlighted', () => {
    const { fixture, input } = setup();
    fixture.componentInstance.selectOnEnter.set(false);
    fixture.detectChanges();
    const scan = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true });
    input.dispatchEvent(scan);
    expect(scan.defaultPrevented).toBe(false);
    expect(fixture.componentInstance.submits).toBe(1);
    expect(fixture.componentInstance.selected).toBeNull();
    input.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true, cancelable: true }),
    );
    input.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
    );
    expect(fixture.componentInstance.selected?.id).toBe('1');
    expect(fixture.componentInstance.submits).toBe(1);
    fixture.destroy();
  });
  it('closes with Escape without selecting or consuming the next form action', () => {
    const { fixture, input } = setup();
    input.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }),
    );
    expect(input.getAttribute('aria-expanded')).toBe('false');
    expect(fixture.componentInstance.selected).toBeNull();
    fixture.destroy();
  });
  it('shows untrusted labels as text and removes its popup when destroyed', () => {
    const { fixture, input } = setup();
    fixture.componentInstance.items.set([
      { id: '3', code: '003', name: '<script>unsafe</script>' },
    ]);
    fixture.detectChanges();
    input.value = 'unsafe';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.nativeElement.querySelector('script')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('<script>unsafe</script>');
    fixture.destroy();
    expect(document.querySelector('[role="listbox"]')).toBeNull();
  });
});

@Component({
  imports: [AutocompleteDirective],
  template: `<input
    [appAutocomplete]="items()"
    [autocompleteFilter]="false"
    (autocompleteQuery)="queries.push($event)"
    (autocompleteSelected)="selected = $event"
  />`,
})
class AsyncHost {
  items = signal<Item[]>([]);
  queries: string[] = [];
  selected: Item | null = null;
}
describe('Autocomplete asynchronous queries', () => {
  it('keeps the newer query scheduled when older options arrive during debounce', () => {
    vi.useFakeTimers();
    const fixture = TestBed.createComponent(AsyncHost);
    try {
      fixture.detectChanges();
      const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
      input.value = 'car';
      input.dispatchEvent(new Event('input', { bubbles: true }));
      vi.advanceTimersByTime(220);
      expect(fixture.componentInstance.queries).toEqual(['car']);
      input.value = 'carne';
      input.dispatchEvent(new Event('input', { bubbles: true }));
      fixture.componentInstance.items.set([{ id: 'old', code: '1', name: 'carbón' }]);
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelectorAll('[role="option"]').length).toBe(0);
      input.dispatchEvent(
        new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
      );
      expect(fixture.componentInstance.selected).toBeNull();
      vi.advanceTimersByTime(220);
      expect(fixture.componentInstance.queries).toEqual(['car', 'carne']);
      fixture.componentInstance.items.set([{ id: 'new', code: '2', name: 'carne' }]);
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('carne');
    } finally {
      fixture.destroy();
      vi.useRealTimers();
    }
  });
});
