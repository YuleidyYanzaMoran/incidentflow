'use client';

import { QueryClientProvider } from '@tanstack/react-query';
import { useEffect, type ReactNode } from 'react';
import { Toaster } from 'sonner';
import { clienteConsultas } from '@/lib/consultas';
import { renovarSesion } from '@/lib/sesion';

export function Proveedores({ children }: { children: ReactNode }) {
  // Al abrir la aplicación se recupera la sesión con la cookie de refresco, si la hay.
  useEffect(() => {
    renovarSesion().catch(() => {
      // El estado de la sesión ya refleja el fallo y ofrece reintentar.
    });
  }, []);

  return (
    <QueryClientProvider client={clienteConsultas}>
      {children}
      <Toaster
        position="top-right"
        toastOptions={{
          style: { background: 'var(--superficie)', color: 'var(--texto)', border: '1px solid var(--borde-fuerte)' },
        }}
      />
    </QueryClientProvider>
  );
}
