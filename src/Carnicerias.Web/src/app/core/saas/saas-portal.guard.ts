import { inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { CanMatchFn } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { CompanySiteContext } from './company-site-context';

export const saasPortalGuard: CanMatchFn = () => {
  if (inject(CompanySiteContext).code) return false;
  return inject(HttpClient).get<{ enabled: boolean }>('/superadmin/api/capabilities')
    .pipe(map(result => result.enabled), catchError(() => of(false)));
};
export const rootPortalGuard: CanMatchFn = () => !inject(CompanySiteContext).code;
