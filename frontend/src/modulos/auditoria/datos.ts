import { keepPreviousData, useQuery } from '@tanstack/react-query';
import type { Tono } from '@/estilos/tema';
import { api } from '@/lib/api';
import type { Pagina } from '@/lib/tipos';

type Valores = Record<string, unknown> | null;

export interface Cambio {
  id: string;
  traza_id: string | null;
  esquema: string;
  tabla: string;
  registro_id: string;
  accion: 'CREAR' | 'MODIFICAR' | 'ELIMINAR';
  valores_antes: Valores;
  valores_despues: Valores;
  usuario_id: string | null;
  correo: string | null;
  ip: string | null;
  fecha: string;
}

export interface Evento {
  id: string;
  traza_id: string | null;
  categoria: 'peticion' | 'acceso' | 'consulta' | 'error';
  nivel: 'info' | 'advertencia' | 'error';
  mensaje: string;
  detalle: string | null;
  metodo: string | null;
  ruta: string | null;
  codigo_estado: number | null;
  duracion_ms: number | null;
  cuerpo_peticion: string | null;
  usuario_id: string | null;
  correo: string | null;
  ip: string | null;
  fecha: string;
}

export interface Traza {
  traza_id: string;
  eventos: Evento[];
  cambios: Cambio[];
}

export const ACCIONES: Record<Cambio['accion'], { texto: string; tono: Tono }> = {
  CREAR: { texto: 'Creación', tono: 'exito' },
  MODIFICAR: { texto: 'Modificación', tono: 'primario' },
  ELIMINAR: { texto: 'Eliminación', tono: 'peligro' },
};

export const CATEGORIAS: Record<Evento['categoria'], string> = {
  peticion: 'Petición',
  acceso: 'Acceso',
  consulta: 'Consulta',
  error: 'Error',
};

export const NIVELES: Record<Evento['nivel'], { texto: string; tono: Tono }> = {
  info: { texto: 'Información', tono: 'neutro' },
  advertencia: { texto: 'Advertencia', tono: 'aviso' },
  error: { texto: 'Error', tono: 'peligro' },
};

export type Filtro = Record<string, string>;

const usePagina = <T>(tipo: 'cambios' | 'eventos', filtro: Filtro, pagina: number) =>
  useQuery({
    queryKey: ['auditoria', tipo, filtro, pagina],
    queryFn: ({ signal }) => api<Pagina<T>>(`/auditoria/${tipo}`, { consulta: { ...filtro, pagina }, senal: signal }),
    placeholderData: keepPreviousData,
    staleTime: 0,
  });

export const useCambios = (filtro: Filtro, pagina: number) => usePagina<Cambio>('cambios', filtro, pagina);
export const useEventos = (filtro: Filtro, pagina: number) => usePagina<Evento>('eventos', filtro, pagina);

export const useTraza = (id: string) =>
  useQuery({
    queryKey: ['auditoria', 'traza', id],
    queryFn: ({ signal }) => api<Traza>(`/auditoria/trazas/${id}`, { senal: signal }),
  });
