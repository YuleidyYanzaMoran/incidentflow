'use client';

import { EncabezadoPagina } from '@/componentes/ui/Superficies';
import { RequiereModulo } from '@/modulos/auth/permisos';
import { Parametros } from '@/modulos/configuracion/Parametros';

export default function PaginaParametros() {
  return (
    <RequiereModulo modulo="configuracion.parametros">
      <EncabezadoPagina titulo="Parámetros del sistema" detalle="Los cambios se aplican a todos los usuarios." />
      <Parametros />
    </RequiereModulo>
  );
}
