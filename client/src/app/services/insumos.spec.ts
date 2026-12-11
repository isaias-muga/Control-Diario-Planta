import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { InsumosService } from './insumos';

describe('InsumosService', () => {
  let service: InsumosService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(InsumosService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('getAll reads the catalog', () => {
    let resultado: unknown;

    service.getAll().subscribe((i) => (resultado = i));
    const req = http.expectOne((r) => r.url.endsWith('/Insumos'));
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 'i1', nombre: 'Sal', unidad: 'Kilogramo', activo: true }]);

    expect(resultado).toEqual([{ id: 'i1', nombre: 'Sal', unidad: 'Kilogramo', activo: true }]);
  });

  it('create sends the name and the unit with POST, never who did it', () => {
    service.create('Sal fina', 'Kilogramo').subscribe();
    const req = http.expectOne((r) => r.url.endsWith('/Insumos'));

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ nombre: 'Sal fina', unidad: 'Kilogramo' });
    req.flush({});
  });

  it('renombrar sends the name, the reason and the version with PUT', () => {
    service.renombrar('abc', 'Cuajo líquido', 'Mal escrito', 'AAE=').subscribe();
    const req = http.expectOne((r) => r.url.endsWith('/Insumos/abc'));

    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ nombre: 'Cuajo líquido', motivo: 'Mal escrito', version: 'AAE=' });
    req.flush({});
  });

  it('desactivar and reactivar send the reason with POST', () => {
    service.desactivar('abc', 'Ya no se compra').subscribe();
    const desactivar = http.expectOne((r) => r.url.endsWith('/Insumos/abc/desactivar'));
    expect(desactivar.request.method).toBe('POST');
    expect(desactivar.request.body).toEqual({ motivo: 'Ya no se compra' });
    desactivar.flush(null, { status: 204, statusText: 'No Content' });

    service.reactivar('abc', 'Se volvió a comprar').subscribe();
    const reactivar = http.expectOne((r) => r.url.endsWith('/Insumos/abc/reactivar'));
    expect(reactivar.request.method).toBe('POST');
    expect(reactivar.request.body).toEqual({ motivo: 'Se volvió a comprar' });
    reactivar.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('getHistorial reads the history of the insumo', () => {
    service.getHistorial('abc').subscribe();
    const req = http.expectOne((r) => r.url.endsWith('/Insumos/abc/historial'));

    expect(req.request.method).toBe('GET');
    req.flush([]);
  });
});
