import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CategoriesPage } from './categories-page';

describe('CategoriesPage', () => {
  const adminSession = {
    userId: 'admin-id',
    username: 'visual-admin',
    expiresAtUtc: '2026-10-08T00:00:00Z',
    context: {
      userId: 'admin-id',
      companyId: 'company-id',
      companyName: 'Empresa Visual',
      branchId: 'branch-id',
      branchName: 'Sucursal Visual',
      permissions: ['platform.users.manage', 'catalog.manage'],
      sessionId: 'session-id',
    },
  };

  beforeEach(() =>
    TestBed.configureTestingModule({
      imports: [CategoriesPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }),
  );

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('changes shared ABM tokens without changing a populated category list or search input', () => {
    const root = document.documentElement;
    const previousTheme = root.getAttribute('data-visual-theme');
    try {
      root.dataset['visualTheme'] = 'original';
      const fixture = TestBed.createComponent(CategoriesPage);
      fixture.detectChanges();
      const http = TestBed.inject(HttpTestingController);
      http.expectOne('/api/sessions/current').flush(adminSession);
      http
        .expectOne((request) => request.url === '/api/admin/categories')
        .flush({
          items: [{ id: 'cat-1', name: 'Vacuno', isActive: true, productCount: 4 }],
          page: 1,
          pageSize: 20,
          totalItems: 1,
          totalPages: 1,
        });
      fixture.detectChanges();

      const host = fixture.nativeElement as HTMLElement;
      const search = host.querySelector('#category-search') as HTMLInputElement;
      search.value = 'Vacu';
      search.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      expect(getComputedStyle(host).getPropertyValue('--admin-abm-surface').trim()).toBe('#ededed');

      root.dataset['visualTheme'] = 'nocturno';
      expect(getComputedStyle(host).getPropertyValue('--admin-abm-surface').trim()).toBe('#24282e');
      expect(getComputedStyle(host).getPropertyValue('--admin-abm-table-head').trim()).toBe(
        '#48392b',
      );
      expect(search.value).toBe('Vacu');
      expect(host.querySelectorAll('tbody tr')).toHaveLength(1);
    } finally {
      if (previousTheme === null) root.removeAttribute('data-visual-theme');
      else root.setAttribute('data-visual-theme', previousTheme);
    }
  });

  it('keeps empty and load-error messages visible in Nocturno', () => {
    const root = document.documentElement;
    const previousTheme = root.getAttribute('data-visual-theme');
    try {
      root.dataset['visualTheme'] = 'nocturno';
      const fixture = TestBed.createComponent(CategoriesPage);
      fixture.detectChanges();
      const http = TestBed.inject(HttpTestingController);
      http.expectOne('/api/sessions/current').flush(adminSession);
      http
        .expectOne((request) => request.url === '/api/admin/categories')
        .flush({
          items: [],
          page: 1,
          pageSize: 20,
          totalItems: 0,
          totalPages: 0,
        });
      fixture.detectChanges();
      const host = fixture.nativeElement as HTMLElement;
      expect(host.querySelector('.state-message[role="status"]')?.textContent).toContain(
        'Todavía no hay categorías',
      );

      host.querySelector<HTMLFormElement>('.search-form')!.dispatchEvent(new Event('submit'));
      http
        .expectOne((request) => request.url === '/api/admin/categories')
        .flush(
          {},
          {
            status: 500,
            statusText: 'Server Error',
          },
        );
      fixture.detectChanges();
      expect(host.querySelector('.error-message[role="alert"]')?.textContent).toContain(
        'No se pudieron cargar',
      );
      expect(getComputedStyle(host).getPropertyValue('--admin-abm-error-ink').trim()).toBe(
        '#ffb4ab',
      );
    } finally {
      if (previousTheme === null) root.removeAttribute('data-visual-theme');
      else root.setAttribute('data-visual-theme', previousTheme);
    }
  });

  it('lists active and inactive categories for the current company', () => {
    const fixture = TestBed.createComponent(CategoriesPage);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/sessions/current').flush(adminSession);
    http
      .expectOne((request) => request.url === '/api/admin/categories')
      .flush({
        items: [
          { id: 'cat-1', name: 'Vacuno', isActive: true, productCount: 4 },
          { id: 'cat-2', name: 'Cerdo', isActive: false, productCount: 1 },
        ],
        page: 1,
        pageSize: 20,
        totalItems: 2,
        totalPages: 1,
      });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('h1')?.textContent).toContain('Categorías');
    expect(page.querySelectorAll('tbody tr')).toHaveLength(2);
    expect(page.textContent).toContain('Vacuno');
    expect(page.textContent).toContain('Inactiva');
    expect(page.textContent).toContain('4 productos');
  });

  it('creates a category and refreshes the list', () => {
    const fixture = TestBed.createComponent(CategoriesPage);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/sessions/current').flush(adminSession);
    http
      .expectOne((request) => request.url === '/api/admin/categories')
      .flush({
        items: [],
        page: 1,
        pageSize: 20,
        totalItems: 0,
        totalPages: 0,
      });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    page.querySelector<HTMLButtonElement>('.create-button')!.click();
    fixture.detectChanges();
    const name = page.querySelector<HTMLInputElement>('#category-name')!;
    name.value = 'Fiambres';
    name.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    page.querySelector<HTMLFormElement>('.editor-form')!.dispatchEvent(new Event('submit'));

    const create = http.expectOne('/api/admin/categories');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual({ name: 'Fiambres' });
    create.flush({ id: 'cat-3', name: 'Fiambres', isActive: true, productCount: 0 });
    http
      .expectOne((request) => request.url === '/api/admin/categories')
      .flush({
        items: [{ id: 'cat-3', name: 'Fiambres', isActive: true, productCount: 0 }],
        page: 1,
        pageSize: 20,
        totalItems: 1,
        totalPages: 1,
      });
    fixture.detectChanges();
    expect(page.textContent).toContain('Categoría creada');
    expect(page.querySelector('tbody')?.textContent).toContain('Fiambres');
  });

  it('warns before inactivating a category and reflects the saved state', () => {
    const fixture = TestBed.createComponent(CategoriesPage);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/sessions/current').flush(adminSession);
    http
      .expectOne((request) => request.url === '/api/admin/categories')
      .flush({
        items: [{ id: 'cat-1', name: 'Vacuno', isActive: true, productCount: 4 }],
        page: 1,
        pageSize: 20,
        totalItems: 1,
        totalPages: 1,
      });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    page.querySelector<HTMLButtonElement>('tbody .toggle-button')!.click();
    fixture.detectChanges();
    expect(page.querySelector('dialog[aria-labelledby="category-action-title"]')).not.toBeNull();
    http.expectNone('/api/admin/categories/cat-1');
    page.querySelector<HTMLButtonElement>('.confirm-category-action')!.click();
    const update = http.expectOne('/api/admin/categories/cat-1');
    expect(update.request.method).toBe('PATCH');
    expect(update.request.body).toEqual({ isActive: false });
    update.flush({ id: 'cat-1', name: 'Vacuno', isActive: false, productCount: 4 });
    fixture.detectChanges();

    expect(page.querySelector('tbody')?.textContent).toContain('Inactiva');
    expect(page.querySelector('dialog[aria-labelledby="category-action-title"]')).toBeNull();
  });

  it('renames a category without changing its state', () => {
    const fixture = TestBed.createComponent(CategoriesPage);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/sessions/current').flush(adminSession);
    http
      .expectOne((request) => request.url === '/api/admin/categories')
      .flush({
        items: [{ id: 'cat-1', name: 'Vacuno', isActive: true, productCount: 4 }],
        page: 1,
        pageSize: 20,
        totalItems: 1,
        totalPages: 1,
      });
    fixture.detectChanges();

    const page = fixture.nativeElement as HTMLElement;
    page.querySelector<HTMLButtonElement>('tbody .row-actions button')!.click();
    fixture.detectChanges();
    expect(page.querySelector('dialog[aria-labelledby="category-editor-title"]')).not.toBeNull();
    const name = page.querySelector<HTMLInputElement>('#category-name')!;
    name.value = 'Carnes vacunas';
    name.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    page.querySelector<HTMLFormElement>('.editor-form')!.dispatchEvent(new Event('submit'));

    const update = http.expectOne('/api/admin/categories/cat-1');
    expect(update.request.body).toEqual({ name: 'Carnes vacunas' });
    update.flush({ id: 'cat-1', name: 'Carnes vacunas', isActive: true, productCount: 4 });
    fixture.detectChanges();
    expect(page.querySelector('tbody')?.textContent).toContain('Carnes vacunas');
    expect(page.querySelector('tbody')?.textContent).toContain('Activa');
  });
  it('keeps the latest autocomplete results when an earlier request arrives late', () => {
    const fixture = TestBed.createComponent(CategoriesPage);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/sessions/current').flush(adminSession);
    http
      .expectOne((r) => r.url === '/api/admin/categories')
      .flush({ items: [], page: 1, pageSize: 20, totalItems: 0, totalPages: 0 });
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;
    const input = host.querySelector<HTMLInputElement>('#category-search')!;
    const search = (text: string) => {
      input.value = text;
      input.dispatchEvent(new Event('input', { bubbles: true }));
      host
        .querySelector('form.search-form')!
        .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
      return http.expectOne(
        (r) => r.url === '/api/admin/categories' && r.params.get('search') === text,
      );
    };
    const earlier = search('Va');
    const latest = search('Pol');
    latest.flush({
      items: [{ id: 'new', name: 'Pollo', isActive: true, productCount: 1 }],
      page: 1,
      pageSize: 20,
      totalItems: 1,
      totalPages: 1,
    });
    earlier.flush({
      items: [{ id: 'old', name: 'Vacuna', isActive: true, productCount: 1 }],
      page: 1,
      pageSize: 20,
      totalItems: 1,
      totalPages: 1,
    });
    fixture.detectChanges();
    expect(host.querySelector('tbody')?.textContent).toContain('Pollo');
    expect(host.querySelector('tbody')?.textContent).not.toContain('Vacuna');
    fixture.destroy();
  });
});
