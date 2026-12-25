import { keepPreviousData, useQuery } from '@tanstack/react-query';
import type { Tono } from '@/estilos/tema';
import { api } from '@/lib/api';
import type { Pagina } from '@/lib/tipos';

export type Prioridad = 'baja' | 'media' | 'alta' | 'critica';
export type Estado = 'pendiente' | 'en_proceso' | 'resuelta' | 'cerrada';

export interface Persona {
  id: string;
  nombre: string;
}

export interface Incidencia {
  id: string;
  numero: number;
  titulo: string;
  descripcion: string;
  prioridad: Prioridad;
  estado: Estado;
  creador: Persona;
  responsable: Persona | null;
  fecha_registro: string;
  fecha_actualizacion: string | null;
  fecha_resolucion: string | null;
}

export interface CambioHistorial {
  accion: string;
  campo: string | null;
  valor_anterior: string | null;
  valor_nuevo: string | null;
  usuario: Persona;
  fecha: string;
}

export interface Panel {
  total: number;
  abiertas: number;
  sin_asignar: number;
  por_estado: { clave: Estado; total: number }[];
  por_prioridad: { clave: Prioridad; total: number }[];
  por_responsable: { responsable: Persona | null; total: number }[];
  horas_promedio_resolucion: number | null;
}

export const PRIORIDADES: Record<Prioridad, { texto: string; tono: Tono }> = {
  baja: { texto: 'Baja', tono: 'neutro' },
  media: { texto: 'Media', tono: 'primario' },
  alta: { texto: 'Alta', tono: 'aviso' },
  critica: { texto: 'Crítica', tono: 'peligro' },
};

export const ESTADOS: Record<Estado, { texto: string; tono: Tono }> = {
  pendiente: { texto: 'Pendiente', tono: 'aviso' },
  en_proceso: { texto: 'En proceso', tono: 'primario' },
  resuelta: { texto: 'Resuelta', tono: 'exito' },
  cerrada: { texto: 'Cerrada', tono: 'neutro' },
};

/** Cambios de estado que admite el backend desde cada estado. */
export const TRANSICIONES: Record<Estado, { a: Estado; texto: string; principal?: boolean }[]> = {
  pendiente: [{ a: 'en_proceso', texto: 'Iniciar', principal: true }],
  en_proceso: [{ a: 'resuelta', texto: 'Resolver', principal: true }],
  resuelta: [
    { a: 'cerrada', texto: 'Cerrar', principal: true },
    { a: 'en_proceso', texto: 'Reabrir' },
  ],
  cerrada: [{ a: 'en_proceso', texto: 'Reabrir', principal: true }],
};

export interface FiltroIncidencias {
  texto: string;
  prioridad: string;
  estado: string;
  /** Id de una persona, o "ninguno" para las que no tienen responsable. */
  responsable: string;
  orden: string;
  pagina: number;
}

export const useIncidencias = ({ responsable, ...filtro }: FiltroIncidencias) =>
  useQuery({
    queryKey: ['incidencias', 'lista', filtro, responsable],
    queryFn: ({ signal }) =>
      api<Pagina<Incidencia>>('/incidencias', {
        senal: signal,
        consulta: {
          ...filtro,
          sin_asignar: responsable === 'ninguno' || undefined,
          responsable_id: responsable === 'ninguno' ? undefined : responsable,
        },
      }),
    placeholderData: keepPreviousData,
  });

export const useIncidencia = (id: string) =>
  useQuery({
    queryKey: ['incidencias', 'detalle', id],
    queryFn: ({ signal }) => api<Incidencia>(`/incidencias/${encodeURIComponent(id)}`, { senal: signal }),
  });

export const useHistorial = (id: string) =>
  useQuery({
    queryKey: ['incidencias', 'historial', id],
    queryFn: ({ signal }) => api<CambioHistorial[]>(`/incidencias/${encodeURIComponent(id)}/historial`, { senal: signal }),
  });

export const useResponsables = (activa: boolean) =>
  useQuery({
    queryKey: ['responsables'],
    queryFn: ({ signal }) => api<Persona[]>('/incidencias/responsables', { senal: signal }),
    enabled: activa,
  });

export const usePanel = () =>
  useQuery({ queryKey: ['incidencias', 'panel'], queryFn: ({ signal }) => api<Panel>('/panel', { senal: signal }) });
