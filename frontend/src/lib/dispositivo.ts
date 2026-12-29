const CLAVE = 'incidentflow-dispositivo';

/**
 * Identifica este navegador ante el backend: entrar otra vez desde aquí reemplaza la sesión anterior
 * en vez de sumar otra. No es un secreto y se conserva al cerrar sesión.
 */
export function obtenerDispositivo(): { dispositivo_id: string; dispositivo_nombre: string } {
  return { dispositivo_id: obtenerId(), dispositivo_nombre: `${navegador()} en ${sistema()}` };
}

function obtenerId(): string {
  try {
    const guardado = localStorage.getItem(CLAVE);
    if (guardado) return guardado;
    const nuevo = crypto.randomUUID();
    localStorage.setItem(CLAVE, nuevo);
    return nuevo;
  } catch {
    // Almacenamiento bloqueado: cada acceso contará como un dispositivo nuevo.
    return crypto.randomUUID();
  }
}

function navegador(): string {
  const agente = navigator.userAgent;
  if (/Edg\//.test(agente)) return 'Edge';
  if (/OPR\//.test(agente)) return 'Opera';
  if (/Firefox\//.test(agente)) return 'Firefox';
  if (/Chrome\//.test(agente)) return 'Chrome';
  if (/Safari\//.test(agente)) return 'Safari';
  return 'Navegador';
}

function sistema(): string {
  const agente = navigator.userAgent;
  if (/Windows/.test(agente)) return 'Windows';
  if (/Android/.test(agente)) return 'Android';
  if (/iPhone|iPad|iPod/.test(agente)) return 'iOS';
  if (/Mac OS X/.test(agente)) return 'macOS';
  if (/Linux/.test(agente)) return 'Linux';
  return 'otro sistema';
}
