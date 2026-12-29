import '@fontsource-variable/inter';
import type { Metadata } from 'next';
import type { ReactNode } from 'react';
import { Proveedores } from '@/componentes/disposicion/Proveedores';
import '@/estilos/globales.css';
import { RegistroEstilos } from '@/estilos/RegistroEstilos';
import { SCRIPT_TEMA } from '@/lib/preferencias';

export const metadata: Metadata = {
  title: { default: 'IncidentFlow', template: '%s · IncidentFlow' },
  description: 'Gestión de incidencias tecnológicas',
};

export default function DisposicionRaiz({ children }: { children: ReactNode }) {
  return (
    <html lang="es" suppressHydrationWarning>
      <head>
        <script dangerouslySetInnerHTML={{ __html: SCRIPT_TEMA }} />
      </head>
      <body>
        <RegistroEstilos>
          <Proveedores>{children}</Proveedores>
        </RegistroEstilos>
      </body>
    </html>
  );
}
