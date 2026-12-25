import { numeroRenovacion, recargarPerfil, renovarSesion, sesionActual } from './sesion';

const BASE = process.env.NEXT_PUBLIC_API_URL ?? '/api';

/** Error que devolvió el backend, con un mensaje que ya se puede mostrar al usuario. */
export class ErrorApi extends Error {
  constructor(
    mensaje: string,
    readonly estado: number,
    readonly codigo: string,
    readonly trazaId?: string,
    /** Segundos que hay que esperar, si el backend suspendió el acceso. */
    readonly esperaSegundos?: number,
  ) {
    super(mensaje);
    this.name = 'ErrorApi';
  }
}

type Valor = string | number | boolean | null | undefined;

interface Opciones {
  metodo?: 'GET' | 'POST' | 'PUT' | 'DELETE';
  cuerpo?: unknown;
  consulta?: Record<string, Valor>;
  senal?: AbortSignal;
  /** Petición que no necesita sesión: un 401 se devuelve tal cual, sin intentar renovarla. */
  publica?: boolean;
}

export async function api<T>(ruta: string, opciones: Opciones = {}): Promise<T> {
  const renovacion = numeroRenovacion();
  let respuesta = await enviar(ruta, opciones);

  if (respuesta.status === 401 && !opciones.publica) {
    // Otra petición pudo renovar mientras esta viajaba: en ese caso basta con repetirla.
    if (numeroRenovacion() === renovacion) await renovarSesion();
    if (sesionActual().estado === 'activa') respuesta = await enviar(ruta, opciones);
  }

  if (respuesta.ok) return (respuesta.status === 204 ? undefined : await respuesta.json()) as T;

  const error = await leerError(respuesta);
  // Un 403 indica que los permisos cambiaron desde que se cargó el perfil.
  if (error.estado === 403 && !opciones.publica) void recargarPerfil();
  throw error;
}

async function enviar(ruta: string, { metodo = 'GET', cuerpo, consulta, senal }: Opciones): Promise<Response> {
  const parametros = new URLSearchParams();
  for (const [nombre, valor] of Object.entries(consulta ?? {})) {
    if (valor !== undefined && valor !== null && valor !== '') parametros.set(nombre, String(valor));
  }
  const cabeceras: Record<string, string> = {};
  if (cuerpo !== undefined) cabeceras['Content-Type'] = 'application/json';

  try {
    return await fetch(`${BASE}${ruta}${parametros.size > 0 ? `?${parametros}` : ''}`, {
      method: metodo,
      headers: cabeceras,
      body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo),
      signal: senal,
      cache: 'no-store',
      // El navegador adjunta las cookies de sesión; JavaScript no las ve.
      credentials: 'same-origin',
    });
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error;
    throw new ErrorApi('No se pudo conectar con el servidor. Revise su conexión e intente de nuevo.', 0, 'SIN_CONEXION');
  }
}

async function leerError(respuesta: Response): Promise<ErrorApi> {
  const datos = (await respuesta.json().catch(() => null)) as {
    title?: string;
    detail?: string;
    codigo?: string;
    traza_id?: string;
  } | null;
  const espera = Number(respuesta.headers.get('Retry-After'));
  return new ErrorApi(
    datos?.detail ?? datos?.title ?? 'El servidor no está disponible. Intente de nuevo en unos minutos.',
    respuesta.status,
    datos?.codigo ?? 'ERROR',
    datos?.traza_id,
    espera > 0 ? espera : undefined,
  );
}

/** Texto para mostrar. Los errores inesperados incluyen la traza, para buscarlos en la auditoría. */
export function mensajeDeError(error: unknown): string {
  if (!(error instanceof ErrorApi)) return 'Ocurrió un error inesperado.';
  return error.estado >= 500 && error.trazaId ? `${error.message} (traza ${error.trazaId})` : error.message;
}
