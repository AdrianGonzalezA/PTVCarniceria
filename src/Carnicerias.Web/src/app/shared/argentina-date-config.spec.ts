import { TestBed } from '@angular/core/testing';
import { DATE_PIPE_DEFAULT_OPTIONS, DatePipe } from '@angular/common';
import { appConfig } from '../app.config';
describe('Argentinian date presentation', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({ providers: [...appConfig.providers, DatePipe] }),
  );
  it('keeps day/month/year and Argentina timezone independently of the computer locale', () => {
    expect(TestBed.inject(DATE_PIPE_DEFAULT_OPTIONS).timezone).toBe('-0300');
    expect(TestBed.inject(DatePipe).transform('2026-12-10T01:30:00Z', 'dd/MM/yyyy HH:mm')).toBe(
      '09/12/2026 22:30',
    );
  });
});
