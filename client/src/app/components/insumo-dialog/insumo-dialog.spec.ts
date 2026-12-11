import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { InsumoDialog } from './insumo-dialog';

describe('InsumoDialog', () => {
  let fixture: ComponentFixture<InsumoDialog>;
  let component: InsumoDialog;
  let http: HttpTestingController;
  let dialogRef: { close: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    dialogRef = { close: vi.fn() };
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: MatDialogRef, useValue: dialogRef }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InsumoDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it.each([
    ['', 'Litro'],
    ['   ', 'Litro'],
    ['a'.repeat(201), 'Litro'],
    ['Sal fina', ''],
  ])('does not send with nombre "%s" and unidad "%s"', (nombre, unidad) => {
    component.form.patchValue({ nombre, unidad } as never);

    component.crear();

    http.expectNone((r) => r.method === 'POST');
    expect(component.form.touched).toBe(true);
  });

  it('has no unit chosen at first: it cannot be changed later', () => {
    expect(component.form.controls.unidad.value).toBe('');
  });

  it('sends the trimmed name and the unit once, even when submitted twice, and closes with the new insumo', () => {
    component.form.patchValue({ nombre: '  Sal fina  ', unidad: 'Kilogramo' });
    const creado = { id: 'i1', nombre: 'Sal fina', unidad: 'Kilogramo', activo: true };

    component.crear();
    component.crear();
    const req = http.expectOne((r) => r.method === 'POST' && r.url.endsWith('/Insumos'));
    expect(req.request.body).toEqual({ nombre: 'Sal fina', unidad: 'Kilogramo' });
    req.flush(creado);

    expect(dialogRef.close).toHaveBeenCalledExactlyOnceWith(creado);
  });

  it('stays open and shows the message of the API when the name is taken', async () => {
    component.form.patchValue({ nombre: 'Sal fina', unidad: 'Kilogramo' });

    component.crear();
    http.expectOne((r) => r.method === 'POST').flush({ error: 'Ya existe un insumo con ese nombre.' }, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(dialogRef.close).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent).toContain('Ya existe un insumo con ese nombre.');
  });
});
