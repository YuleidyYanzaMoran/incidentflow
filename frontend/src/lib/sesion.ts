import { create } from 'zustand';
import type { Perfil, SesionIniciada } from '@/modulos/auth/tipos';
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

// El token vive solo en memoria: al recargar se obtiene otro con la cookie HttpOnly de refresco.
let token: string | null = null;
let renovacion: Promise<void> | null = null;

export const tokenDeAcceso = () => token;

const canal = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('incidentflow-sesion');
canal?.addEventListener('message', () => cerrarLocal('La sesión se cerró en otra pestaña.'));

export function abrirSesion(sesion: SesionIniciada) {
  // Otra persona pudo entrar en este navegador: no debe ver los datos de la anterior.
  if (sesionActual().perfil?.id !== sesion.usuario.id) clienteConsultas.clear();
  token = sesion.token_acceso;
  useSesion.setState({ estado: 'activa', perfil: sesion.usuario, motivoCierre: null });
}

function cerrarLocal(motivo: string | null) {
  const estabaActiva = sesionActual().estado === 'activa';
  token = null;
  clienteConsultas.clear();
  useSesion.setState({ estado: 'anonima', perfil: null, motivoCierre: estabaActiva ? motivo : sesionActual().motivoCierre });
}

export async function cerrarSesion() {
  try {
    await api('/auth/cierre', { metodo: 'POST', publica: true });
  } finally {
    cerrarLocal(null);
    canal?.postMessage('cierre');
  }
}

/** Obtiene otro token de acceso. Las llamadas simultáneas comparten la misma renovación. */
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
      abrirSesion(await api<SesionIniciada>('/auth/refresco', { metodo: 'POST', publica: true }));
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
