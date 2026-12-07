import {Component} from '@angular/core';
import {RouterLink} from '@angular/router';
import {CompanyBrand} from '../../core/company/company-brand';
import {AdminAreaTabs} from './admin-area-tabs';
import {CompanyProfilePanel} from './company-profile-panel';

@Component({
  selector: 'app-company-profile-page',
  imports: [RouterLink, CompanyBrand, AdminAreaTabs, CompanyProfilePanel],
  styleUrls: ['./admin-page.scss'],
  template: `
    <main class="admin-shell">
      <header class="app-header">
        <a class="brand" routerLink="/admin/organization" aria-label="Volver a Organización">
          <app-company-brand subtitle="Administración" />
        </a>
      </header>
      <div class="workspace">
        <app-admin-area-tabs area="configuration" />
        <a class="back-link" routerLink="/admin/organization">← Volver a Organización</a>
        <p class="eyebrow">Organización</p>
        <h1>Datos de empresa y logo</h1>
        <app-company-profile-panel />
      </div>
    </main>
  `,
})
export class CompanyProfilePage {}
