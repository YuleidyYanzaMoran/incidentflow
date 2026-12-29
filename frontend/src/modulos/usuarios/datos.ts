import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api';
import type { Pagina, Permiso } from '@/lib/tipos';

export interface Usuario {
  id: string;
  nombre: string;
  correo: string;
  rol_id: string;
  rol: string;
  activo: boolean;
  debe_cambiar_clave: boolean;
  fecha_creacion: string;
}

export interface RolAsignable {
  id: string;
  codigo: string;
  nombre: string;
}

export interface PermisoUsuario {
  modulo: string;
  nombre: string;
  plantilla: Permiso;
  efectivo: Permiso;
}

export interface FiltroUsuarios {
  texto: string;
  rol_id: string;
  activo: string;
  pagina: number;
}

export const useUsuarios = (filtro: FiltroUsuarios) =>
  useQuery({
    queryKey: ['usuarios', 'lista', filtro],
    queryFn: ({ signal }) => api<Pagina<Usuario>>('/usuarios', { consulta: { ...filtro }, senal: signal }),
    placeholderData: keepPreviousData,
  });

/** Roles que puede asignar quien usa la pantalla. */
export const useRolesAsignables = () =>
  useQuery({
    queryKey: ['usuarios', 'roles'],
    queryFn: ({ signal }) => api<RolAsignable[]>('/usuarios/roles', { senal: signal }),
  });

export const usePermisosUsuario = (id: string) =>
  useQuery({
    queryKey: ['permisos-usuario', id],
    queryFn: ({ signal }) => api<PermisoUsuario[]>(`/usuarios/${id}/permisos`, { senal: signal }),
    // El formulario parte de estos datos: siempre deben ser los vigentes.
    gcTime: 0,
  });
