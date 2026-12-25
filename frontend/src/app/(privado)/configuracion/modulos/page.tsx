'use client';

import { EncabezadoPagina } from '@/componentes/ui/Superficies';
import { RequiereModulo } from '@/modulos/auth/permisos';
import { Modulos } from '@/modulos/configuracion/Modulos';

export default function PaginaModulos() {
  return (
    <RequiereModulo modulo="configuracion.modulos">
      <EncabezadoPagina titulo="Módulos" detalle="Nombre, icono, orden y estado de cada sección." />
      <Modulos />
    </RequiereModulo>
  );
}
