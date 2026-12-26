'use client';

import { useRouter } from 'next/navigation';
import { useEffect } from 'react';
import { Cargando, EstadoVacio } from '@/componentes/ui/Estados';
import { usePermiso } from '@/modulos/auth/permisos';

/** Configuración no tiene pantalla propia: lleva a la primera sección permitida. */
export default function PaginaConfiguracion() {
  const router = useRouter();
  const roles = usePermiso('configuracion.roles');
  const modulos = usePermiso('configuracion.modulos');
  const parametros = usePermiso('configuracion.parametros');
  const seccion = roles ? 'roles' : modulos ? 'modulos' : parametros ? 'parametros' : null;

  useEffect(() => {
    if (seccion) router.replace(`/configuracion/${seccion}`);
  }, [seccion, router]);

  return seccion ? <Cargando /> : <EstadoVacio titulo="No tiene acceso a ninguna sección de configuración" />;
}
