'use client';

import { EncabezadoPagina } from '@/componentes/ui/Superficies';
import { RequiereModulo } from '@/modulos/auth/permisos';
import { Roles } from '@/modulos/configuracion/Roles';

export default function PaginaRoles() {
  return (
    <RequiereModulo modulo="configuracion.roles">
      <EncabezadoPagina titulo="Roles y permisos" detalle="Qué puede hacer cada tipo de usuario." />
      <Roles />
    </RequiereModulo>
  );
}
