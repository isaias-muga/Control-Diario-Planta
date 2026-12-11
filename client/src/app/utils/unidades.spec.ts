import { etiquetaUnidad, OPCIONES_UNIDAD } from './unidades';

describe('unidades', () => {
  it('names every unit of the API in plural', () => {
    expect(etiquetaUnidad('Litro')).toBe('Litros');
    expect(etiquetaUnidad('Kilogramo')).toBe('Kilogramos');
    expect(etiquetaUnidad('Unidad')).toBe('Unidades');
    expect(etiquetaUnidad('Sobre')).toBe('Sobres');
  });

  it('shows an unknown unit as it came', () => {
    expect(etiquetaUnidad('Bolsa')).toBe('Bolsa');
  });

  it('offers the six units of the API in the select', () => {
    expect(OPCIONES_UNIDAD.map((o) => o.valor)).toEqual(['Kilogramo', 'Gramo', 'Litro', 'Mililitro', 'Unidad', 'Sobre']);
    expect(OPCIONES_UNIDAD[2].etiqueta).toBe('Litros');
  });
});
