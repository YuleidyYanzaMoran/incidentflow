'use client';

import { useRouter } from 'next/navigation';
import { useEffect } from 'react';
import { Cargando, EstadoVacio } from '@/componentes/ui/Estados';
import { usePermiso } from '@/modulos/auth/permisos';

export default function Inicio() {
  const router = useRouter();
  const panel = usePermiso('panel');
  const incidencias = usePermiso('incidencias');
  const destino = panel ? '/panel' : incidencias ? '/incidencias' : null;

  useEffect(() => {
    if (destino) router.replace(destino);
  }, [destino, router]);

  return destino ? <Cargando /> : <EstadoVacio titulo="Le damos la bienvenida" detalle="Use el menú para continuar." />;
}
