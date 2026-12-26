import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api';
import type { Permiso } from '@/lib/tipos';

export interface Modulo {
  id: string;
  codigo: string;
  nombre: string;
  icono: string;
  visible_en_menu: boolean;
  padre_id: string | null;
  posicion: number;
  activo: boolean;
  ambito: 'general' | 'administrativo' | 'superadmin';
  acciones_aplicables: Permiso;
}

export interface Rol {
  id: string;
  codigo: string;
  nombre: string;
  nivel: number;
  es_administrativo: boolean;
  es_sistema: boolean;
  alcance_incidencias: 'propias' | 'todas';
}

export interface Parametro {
  clave: string;
  valor: string;
  tipo: 'entero' | 'lista_enteros';
  minimo: number;
  maximo: number;
  descripcion: string;
  fecha_actualizacion: string | null;
}

export const useModulos = () =>
  useQuery({
    queryKey: ['modulos'],
    queryFn: ({ signal }) => api<Modulo[]>('/configuracion/modulos', { senal: signal }),
  });

export const useRoles = () =>
  useQuery({
    queryKey: ['roles'],
    queryFn: ({ signal }) => api<Rol[]>('/configuracion/roles', { senal: signal }),
  });

export const usePlantilla = (rolId: string) =>
  useQuery({
    queryKey: ['plantilla', rolId],
    queryFn: ({ signal }) => api<Permiso[]>(`/configuracion/roles/${rolId}/plantilla`, { senal: signal }),
    // El formulario parte de estos datos: siempre deben ser los vigentes.
    gcTime: 0,
  });

export const useParametros = () =>
  useQuery({
    queryKey: ['parametros'],
    queryFn: ({ signal }) => api<Parametro[]>('/configuracion/parametros', { senal: signal }),
  });

/** Lo máximo que un rol puede recibir en un módulo, o null si no le corresponde. Son las reglas del backend. */
export function permisoMaximo(rol: Rol, modulo: Modulo): Permiso | null {
  const esSuperadmin = rol.codigo === 'superadmin';
  if (modulo.ambito === 'superadmin' && !esSuperadmin) return null;
  if (modulo.ambito === 'administrativo' && !rol.es_administrativo) return null;
  const maximo = modulo.acciones_aplicables;
  return modulo.codigo === 'incidencias' && !rol.es_administrativo ? { ...maximo, eliminacion: false } : maximo;
}
