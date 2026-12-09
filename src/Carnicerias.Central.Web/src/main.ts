import { LOCALE_ID } from "@angular/core";
import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from "@angular/common";
import localeEsAr from "@angular/common/locales/es-AR";import { provideHttpClient } from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';

// Angular HttpClient setup: https://angular.dev/guide/http/setup
registerLocaleData(localeEsAr); bootstrapApplication( App, { providers: [provideHttpClient(),
    { provide: LOCALE_ID, useValue: "es-AR" },
    {
      provide: DATE_PIPE_DEFAULT_OPTIONS,
      useValue: { dateFormat: "dd/MM/yyyy", timezone: "-0300" },
    },
  ],
}).catch((error) => {
  console.error('No se pudo iniciar la administración central.', error);
});
