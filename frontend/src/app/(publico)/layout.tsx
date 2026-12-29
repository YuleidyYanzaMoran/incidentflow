'use client';

import { useRouter } from 'next/navigation';
import { useEffect, type ReactNode } from 'react';
import { PantallaSesion } from '@/componentes/disposicion/PantallaSesion';
import { useSesion } from '@/lib/sesion';

export default function DisposicionPublica({ children }: { children: ReactNode }) {
  const router = useRouter();
  const estado = useSesion((s) => s.estado);

  useEffect(() => {
    if (estado === 'activa') router.replace('/');
  }, [estado, router]);

  return estado === 'anonima' ? children : <PantallaSesion />;
}
