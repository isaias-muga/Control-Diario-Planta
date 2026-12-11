import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { InsumosCatalogo } from './insumos-catalogo';
import { cerrarSesionDePrueba, iniciarSesionDePrueba } from '../../testing/sesion';
import { Rol } from '../../utils/jwt';

describe('InsumosCatalogo', () => {
  afterEach(() => cerrarSesionDePrueba());

  const catalogo = [
    { id: 'i1', nombre: 'Cuajo líquido', unidad: 'Litro', activo: true, version: 'AQ==' },
    { id: 'i2', nombre: 'Fermento viejo', unidad: 'Sobre', activo: false, version: 'Ag==' },
    { id: 'i3', nombre: 'Sal fina', unidad: 'Kilogramo', activo: true, version: 'Aw==' },
  ];

  async function abrir(rol: Rol): Promise<{ fixture: ComponentFixture<InsumosCatalogo>; el: HTMLElement; http: HttpTestingController }> {
    iniciarSesionDePrueba(rol);
    TestBed.configureTestingModule({
      imports: [InsumosCatalogo],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(InsumosCatalogo);
    await fixture.whenStable();
    http.expectOne((r) => r.url.endsWith('/Insumos')).flush(catalogo);
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement, http };
  }

  const botones = (el: HTMLElement): string[] => Array.from(el.querySelectorAll('button')).map((b) => b.textContent?.trim() ?? '');
  // One string per row: the text of each cell, trimmed and joined by a space
  const filas = (el: HTMLElement): string[] =>
    Array.from(el.querySelectorAll('tr.mat-mdc-row')).map((f) =>
      Array.from(f.querySelectorAll('td'))
        .map((c) => Array.from(c.querySelectorAll('.nombre, .marca-inactivo')).map((s) => s.textContent?.trim()).join(' ') || (c.textContent?.trim() ?? ''))
        .filter((t) => t !== '')
        .join(' '),
    );

  it('lists the active insumos with their unit in plural and hides the inactive ones', async () => {
    const { el } = await abrir('Oficina');

    expect(filas(el)).toEqual(['Cuajo líquido Litros', 'Sal fina Kilogramos']);
  });

  it('shows the inactive insumos, marked, when asked', async () => {
    const { el, fixture } = await abrir('Admin');

    (el.querySelector('.mostrar-inactivos input') as HTMLInputElement).click();
    await fixture.whenStable();
    fixture.detectChanges();

    const fila = filas(el).find((f) => f.startsWith('Fermento viejo'));
    expect(fila).toBe('Fermento viejo Inactivo Sobres');
  });

  it('offers "Nuevo insumo" to an admin only', async () => {
    expect(botones((await abrir('Admin')).el)).toContain('Nuevo insumo');
    cerrarSesionDePrueba();
    TestBed.resetTestingModule();
    expect(botones((await abrir('Oficina')).el)).not.toContain('Nuevo insumo');
    cerrarSesionDePrueba();
    TestBed.resetTestingModule();
    expect(botones((await abrir('Consulta')).el)).not.toContain('Nuevo insumo');
  });

  it('shows an error and a retry when the catalog cannot be read', async () => {
    iniciarSesionDePrueba('Admin');
    TestBed.configureTestingModule({
      imports: [InsumosCatalogo],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(InsumosCatalogo);
    await fixture.whenStable();
    http.expectOne((r) => r.url.endsWith('/Insumos')).flush(null, { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('[role="alert"]')?.textContent).toContain('No se pudieron cargar los insumos.');
    expect(botones(el)).toContain('Reintentar');
  });
});
