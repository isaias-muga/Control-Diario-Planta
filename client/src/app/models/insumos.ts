/** The units an insumo can be counted in (UnidadMedida in the API, by name). */
export const UNIDADES = ['Kilogramo', 'Gramo', 'Litro', 'Mililitro', 'Unidad', 'Sobre'] as const;
export type Unidad = (typeof UNIDADES)[number];

/** An item of the catalog of insumos. */
export interface Insumo {
  id: string;
  nombre: string;
  unidad: Unidad;
  /** An inactive insumo is not offered for new purchases but keeps its stock and history. */
  activo: boolean;
  /** Row version (base64): renaming must send it back. */
  version?: string | null;
}
