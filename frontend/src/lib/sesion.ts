import { create } from 'zustand';
import type { Perfil } from '@/modulos/auth/tipos';
import { api, ErrorApi } from './api';
import { clienteConsultas } from './consultas';

interface EstadoSesion {
  estado: 'cargando' | 'anonima' | 'activa' | 'sin_conexion';
  perfil: Perfil | null;
  /** Por qué se cerró la sesión, para explicarlo en la pantalla de acceso. */
  motivoCierre: string | null;
}

export const useSesion = create<EstadoSesion>(() => ({ estado: 'cargando', perfil: null, motivoCierre: null }));

export const sesionActual = () => useSesion.getState();

// Los tokens viajan en cookies HttpOnly: aquí solo se sabe quién entró, nunca se ve un token.
let renovaciones = 0;
let renovacion: Promise<void> | null = null;

/** Cambia cada vez que se renueva: indica si la sesión se renovó mientras una petición viajaba. */
export const numeroRenovacion = () => renovaciones;

type Aviso = { tipo: 'cierre' } | { tipo: 'entrada'; usuario: string };

const canal = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('incidentflow-sesion');
const avisar = (aviso: Aviso) => canal?.postMessage(aviso);

canal?.addEventListener('message', ({ data }: MessageEvent<Aviso>) => {
  if (data.tipo === 'cierre') cerrarLocal('La sesión se cerró en otra pestaña.');
  // Las cookies son comunes a todas las pestañas: si entró otra persona, esta también debe cambiar.
  else if (data.usuario !== sesionActual().perfil?.id) void renovarSesion().catch(() => undefined);
});

export function abrirSesion(perfil: Perfil) {
  renovaciones++;
  if (sesionActual().perfil?.id !== perfil.id) {
    // Otra persona pudo entrar en este navegador: no debe ver los datos de la anterior.
    clienteConsultas.clear();
    avisar({ tipo: 'entrada', usuario: perfil.id });
  }
  useSesion.setState({ estado: 'activa', perfil, motivoCierre: null });
}

function cerrarLocal(motivo: string | null) {
  const estabaActiva = sesionActual().estado === 'activa';
  clienteConsultas.clear();
  useSesion.setState({ estado: 'anonima', perfil: null, motivoCierre: estabaActiva ? motivo : sesionActual().motivoCierre });
}

export async function cerrarSesion() {
  try {
    await api('/auth/cierre', { metodo: 'POST', publica: true });
  } finally {
    cerrarLocal(null);
    avisar({ tipo: 'cierre' });
  }
}

/** Pide otras cookies de sesión. Las llamadas simultáneas comparten la misma renovación. */
export function renovarSesion(): Promise<void> {
  renovacion ??= conCandado(renovar).finally(() => {
    renovacion = null;
  });
  return renovacion;
}

/** El token de refresco es de un solo uso y lo comparten todas las pestañas: deben renovar por turnos. */
function conCandado(tarea: () => Promise<void>): Promise<void> {
  return 'locks' in navigator ? navigator.locks.request('incidentflow-refresco', tarea) : tarea();
}

async function renovar(): Promise<void> {
  for (let intento = 1; ; intento++) {
    try {
      abrirSesion(await api<Perfil>('/auth/refresco', { metodo: 'POST', publica: true }));
      return;
    } catch (error) {
      if (!(error instanceof ErrorApi)) throw error;
      if (error.codigo === 'RENOVACION_EN_CURSO' && intento < 4) {
        await new Promise((seguir) => setTimeout(seguir, 700));
        continue;
      }
      if (error.estado === 401) {
        cerrarLocal(error.message);
        return;
      }
      // Un corte de red o un reinicio del servidor no debe sacar al usuario.
      if (sesionActual().estado !== 'activa') useSesion.setState({ estado: 'sin_conexion' });
      throw error;
    }
  }
}

export async function recargarPerfil(): Promise<void> {
  try {
    const perfil = await api<Perfil>('/auth/yo');
    useSesion.setState({ perfil });
  } catch {
    // Si falla, se conserva el perfil anterior; el backend autoriza cada petición de todos modos.
  }
}
