import { expect, test, type Page } from '../fixtures';
import {
  PASSWORD_PROPIA,
  abrirDialogo,
  cabecerasAutenticadas,
  crearUsuarioListoPorApi,
  loginComo,
  loginYEsperarInicio,
  nombreUnico,
  rellenar,
} from '../helpers';

// The catalog of insumos: the Admin creates, renames and deactivates (with a reason and a history); the others only read it.

function fila(page: Page, nombre: string) {
  return page.getByRole('row', { name: new RegExp(nombre) });
}

async function abrirCatalogo(page: Page): Promise<void> {
  await page.getByRole('link', { name: 'Insumos' }).click();
  await expect(page.getByRole('heading', { name: 'Catálogo de insumos' })).toBeVisible();
}

async function crearInsumo(page: Page, nombre: string, unidad: string): Promise<void> {
  const dialogo = await abrirDialogo(page.getByRole('button', { name: 'Nuevo insumo' }));
  await rellenar(dialogo.getByLabel('Nombre'), nombre);
  await dialogo.getByRole('combobox', { name: 'Unidad' }).click();
  await page.getByRole('option', { name: unidad, exact: true }).click();
  await expect(page.getByRole('listbox')).toHaveCount(0);
  await dialogo.getByRole('button', { name: 'Crear' }).click();
  await expect(dialogo).toBeHidden();
}

test('insumos: the admin creates an insumo, renames it with a reason and deactivates it; the history keeps both', async ({ page }) => {
  const nombre = nombreUnico();
  await loginYEsperarInicio(page);
  await abrirCatalogo(page);

  await crearInsumo(page, nombre, 'Litros');
  await expect(fila(page, nombre)).toContainText('Litros');

  // Rename: the old name stays in the history
  await fila(page, nombre).getByRole('button', { name: `Acciones de ${nombre}` }).click();
  const renombrar = await abrirDialogo(page.getByRole('menuitem', { name: 'Corregir nombre' }));
  await rellenar(renombrar.getByLabel('Nombre'), `${nombre} bovino`);
  await rellenar(renombrar.getByLabel('Motivo'), 'Faltaba el origen');
  await renombrar.getByRole('button', { name: 'Corregir' }).click();
  await expect(renombrar).toBeHidden();
  await expect(fila(page, `${nombre} bovino`)).toBeVisible();

  // Deactivate: it leaves the list unless asked for, and is never deleted
  await fila(page, `${nombre} bovino`).getByRole('button', { name: `Acciones de ${nombre} bovino` }).click();
  const desactivar = await abrirDialogo(page.getByRole('menuitem', { name: 'Desactivar' }));
  await expect(desactivar).toContainText('Su stock y su historial se conservan');
  await rellenar(desactivar.getByLabel('Motivo'), 'Ya no se compra');
  await desactivar.getByRole('button', { name: 'Desactivar' }).click();
  await expect(desactivar).toBeHidden();
  await expect(fila(page, `${nombre} bovino`)).toHaveCount(0);

  await page.getByRole('checkbox', { name: 'Mostrar inactivos' }).check();
  await expect(fila(page, `${nombre} bovino`)).toContainText('Inactivo');

  await fila(page, `${nombre} bovino`).getByRole('button', { name: `Acciones de ${nombre} bovino` }).click();
  const historial = await abrirDialogo(page.getByRole('menuitem', { name: 'Historial' }));
  await expect(historial).toContainText('Motivo: Ya no se compra');
  await expect(historial).toContainText(`Nombre: ${nombre} → ${nombre} bovino`);
  await expect(historial).toContainText('Motivo: Faltaba el origen');
});

test('insumos: a name already in the catalog is refused with a clear message', async ({ page }) => {
  const nombre = nombreUnico();
  await loginYEsperarInicio(page);
  await abrirCatalogo(page);
  await crearInsumo(page, nombre, 'Kilogramos');

  const dialogo = await abrirDialogo(page.getByRole('button', { name: 'Nuevo insumo' }));
  await rellenar(dialogo.getByLabel('Nombre'), `  ${nombre}  `);
  await dialogo.getByRole('combobox', { name: 'Unidad' }).click();
  await page.getByRole('option', { name: 'Unidades', exact: true }).click();
  await dialogo.getByRole('button', { name: 'Crear' }).click();

  await expect(dialogo.getByRole('alert')).toHaveText('Ya existe un insumo con ese nombre.');
  await dialogo.getByRole('button', { name: 'Cancelar' }).click();
  await expect(fila(page, nombre)).toHaveCount(1);
});

test('insumos: Oficina and Consulta read the catalog but cannot change it, and the server refuses it', async ({ request, browser }) => {
  const nombre = nombreUnico();
  const headers = await cabecerasAutenticadas(request);
  const creado = await request.post('/api/Insumos', { headers, data: { nombre, unidad: 'Sobre' } });
  expect(creado.status()).toBe(201);
  const { id } = await creado.json();

  for (const rol of ['Oficina', 'Consulta'] as const) {
    const persona = await crearUsuarioListoPorApi(request, rol);
    const contexto = await browser.newContext();
    const otra = await contexto.newPage();
    await loginComo(otra, persona);
    await abrirCatalogo(otra);
    await expect(fila(otra, nombre)).toContainText('Sobres');
    await expect(otra.getByRole('button', { name: 'Nuevo insumo' })).toHaveCount(0);

    await fila(otra, nombre).getByRole('button', { name: `Acciones de ${nombre}` }).click();
    await expect(otra.getByRole('menuitem', { name: 'Historial' })).toBeVisible(); // they can read it
    await expect(otra.getByRole('menuitem', { name: 'Corregir nombre' })).toHaveCount(0);
    await expect(otra.getByRole('menuitem', { name: 'Desactivar' })).toHaveCount(0);
    await contexto.close();

    const login = await request.post('/api/Auth/login', { data: { username: persona.username, password: PASSWORD_PROPIA } });
    const suyas = { Authorization: `Bearer ${(await login.json()).token}` };
    expect((await request.post('/api/Insumos', { headers: suyas, data: { nombre: `${nombre} otro`, unidad: 'Litro' } })).status()).toBe(403);
    expect((await request.post(`/api/Insumos/${id}/desactivar`, { headers: suyas, data: { motivo: 'Intento no permitido' } })).status()).toBe(403);
    expect((await request.get(`/api/Insumos/${id}/historial`, { headers: suyas })).status()).toBe(200);
    expect((await request.delete(`/api/Insumos/${id}`, { headers: suyas })).status()).toBeGreaterThanOrEqual(403);
  }
});
