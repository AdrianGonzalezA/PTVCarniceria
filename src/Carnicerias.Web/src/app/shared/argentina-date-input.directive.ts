import {
  AfterViewInit,
  Directive,
  ElementRef,
  EventEmitter,
  Input,
  OnDestroy,
  Output,
  forwardRef,
  inject,
} from '@angular/core';
import {
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';
import { ArgentinaDateInput } from '../../../../shared-ui/argentina-date-input';
@Directive({
  selector: 'input[appArgentinaDate]',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => ArgentinaDateInputDirective),
      multi: true,
    },
    {
      provide: NG_VALIDATORS,
      useExisting: forwardRef(() => ArgentinaDateInputDirective),
      multi: true,
    },
  ],
})
export class ArgentinaDateInputDirective
  implements AfterViewInit, OnDestroy, ControlValueAccessor, Validator
{
  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef);
  private control: ArgentinaDateInput | null = null;
  private current = '';
  private disabled: boolean | null = null;
  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;
  private onValidation: () => void = () => undefined;
  @Input() set appArgentinaDate(value: string | null | undefined) {
    this.writeValue(value ?? '');
  }
  @Output() readonly appArgentinaDateChange = new EventEmitter<string>();
  ngAfterViewInit(): void {
    this.control = new ArgentinaDateInput(
      this.element.nativeElement,
      (value) => {
        this.current = value;
        this.onChange(value);
        this.appArgentinaDateChange.emit(value);
      },
      () => this.onTouched(),
      () => this.onValidation(),
    );
    this.control.writeValue(this.current);
    if (this.disabled !== null) this.control.setDisabled(this.disabled);
  }
  writeValue(value: string | null): void {
    this.current = value ?? '';
    this.control?.writeValue(this.current);
  }
  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }
  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }
  registerOnValidatorChange(fn: () => void): void {
    this.onValidation = fn;
  }
  validate(): ValidationErrors | null {
    return this.control?.invalid ? { argentinaDate: true } : null;
  }
  setDisabledState(disabled: boolean): void {
    this.disabled = disabled;
    this.control?.setDisabled(disabled);
  }
  validateAndReport(): boolean {
    return this.control?.validateAndReport() ?? true;
  }
  ngOnDestroy(): void {
    this.control?.destroy();
  }
}
