import { Unidad, UNIDADES } from '../models/insumos';

const PLURALES: Record<Unidad, string> = {
  Kilogramo: 'Kilogramos',
  Gramo: 'Gramos',
  Litro: 'Litros',
  Mililitro: 'Mililitros',
  Unidad: 'Unidades',
  Sobre: 'Sobres',
};

/** The name of a unit for people ("Litro" -> "Litros"). An unknown value is shown as it came. */
export function etiquetaUnidad(unidad: string): string {
  return PLURALES[unidad as Unidad] ?? unidad;
}

/** The options of the unit select, in the order of the API. */
export const OPCIONES_UNIDAD: { valor: Unidad; etiqueta: string }[] = UNIDADES.map((u) => ({ valor: u, etiqueta: PLURALES[u] }));
