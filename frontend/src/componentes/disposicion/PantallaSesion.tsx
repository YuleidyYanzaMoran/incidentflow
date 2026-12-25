'use client';

import { Boton } from '@/componentes/ui/Boton';
import { Cargando, EstadoVacio } from '@/componentes/ui/Estados';
import { renovarSesion, useSesion } from '@/lib/sesion';

/** Lo que se ve mientras todavía no se sabe si hay una sesión. */
export function PantallaSesion() {
  const sinConexion = useSesion((s) => s.estado === 'sin_conexion');
  if (!sinConexion) return <Cargando />;
  return (
    <EstadoVacio titulo="No se pudo conectar con el servidor" detalle="Compruebe que el servicio esté encendido.">
      <Boton onClick={() => void renovarSesion().catch(() => undefined)}>Reintentar</Boton>
    </EstadoVacio>
  );
}
