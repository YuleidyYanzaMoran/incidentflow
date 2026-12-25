'use client';

import { useServerInsertedHTML } from 'next/navigation';
import { useState, type ReactNode } from 'react';
import { ServerStyleSheet, StyleSheetManager } from 'styled-components';

/** Incluye en el HTML del servidor los estilos de styled-components, para que la página no aparezca sin estilo. */
export function RegistroEstilos({ children }: { children: ReactNode }) {
  const [hoja] = useState(() => new ServerStyleSheet());

  useServerInsertedHTML(() => {
    const estilos = hoja.getStyleElement();
    hoja.instance.clearTag();
    return <>{estilos}</>;
  });

  if (typeof window !== 'undefined') return <>{children}</>;
  return <StyleSheetManager sheet={hoja.instance}>{children}</StyleSheetManager>;
}
