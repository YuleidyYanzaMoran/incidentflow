'use client';

import { useState } from 'react';
import { EstadoVacio } from '@/componentes/ui/Estados';
import { EncabezadoPagina, Pestanas } from '@/componentes/ui/Superficies';
import { RequiereModulo, usePermiso } from '@/modulos/auth/permisos';
import { Modulos } from '@/modulos/configuracion/Modulos';
import { Parametros } from '@/modulos/configuracion/Parametros';
import { Roles } from '@/modulos/configuracion/Roles';

const SECCIONES = {
  roles: { texto: 'Roles y permisos', Contenido: Roles },
  modulos: { texto: 'Módulos', Contenido: Modulos },
  parametros: { texto: 'Parámetros', Contenido: Parametros },
};

type Seccion = keyof typeof SECCIONES;

export default function PaginaConfiguracion() {
  return (
    <RequiereModulo modulo="configuracion">
      <EncabezadoPagina titulo="Configuración" detalle="Los cambios se aplican a todos los usuarios." />
      <Secciones />
    </RequiereModulo>
  );
}

function Secciones() {
  const permisos: Record<Seccion, boolean> = {
    roles: usePermiso('configuracion.roles'),
    modulos: usePermiso('configuracion.modulos'),
    parametros: usePermiso('configuracion.parametros'),
  };
  const [elegida, setElegida] = useState<Seccion>('roles');
  const visibles = (Object.keys(SECCIONES) as Seccion[]).filter((s) => permisos[s]);
  const actual = visibles.includes(elegida) ? elegida : visibles[0];
  if (!actual) return <EstadoVacio titulo="No tiene acceso a ninguna sección de configuración" />;

  const { Contenido } = SECCIONES[actual];
  return (
    <>
      <Pestanas
        opciones={visibles.map((valor) => ({ valor, texto: SECCIONES[valor].texto }))}
        valor={actual}
        alCambiar={setElegida}
      />
      <Contenido />
    </>
  );
}
