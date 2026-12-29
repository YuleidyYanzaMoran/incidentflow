'use client';

import type { ReactNode } from 'react';
import { EstadoVacio } from '@/componentes/ui/Estados';
import { useSesion } from '@/lib/sesion';
import type { Accion } from '@/lib/tipos';

/** Decide qué se muestra. Quien autoriza de verdad es el backend, en cada petición. */
export function usePermiso(modulo: string, accion: Accion = 'lectura'): boolean {
  return useSesion((s) => s.perfil?.permisos.some((p) => p.modulo === modulo && p[accion]) ?? false);
}

/** Muestra la pantalla solo si el usuario puede leer el módulo. */
export function RequiereModulo({ modulo, children }: { modulo: string; children: ReactNode }) {
  return usePermiso(modulo) ? (
    children
  ) : (
    <EstadoVacio titulo="No tiene acceso a esta sección" detalle="Si la necesita, pida el permiso a un administrador." />
  );
}
