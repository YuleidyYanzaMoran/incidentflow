export interface Pagina<T> {
  elementos: T[];
  numero_pagina: number;
  tamano: number;
  total: number;
}

export type Accion = 'lectura' | 'escritura' | 'actualizacion' | 'eliminacion';

export type Permiso = { modulo: string } & Record<Accion, boolean>;
