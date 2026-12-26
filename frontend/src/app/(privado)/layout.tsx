'use client';

import { Menu as IconoMenu, PanelLeft, SunMoon } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useEffect, type ReactNode } from 'react';
import styled from 'styled-components';
import { Menu } from '@/componentes/disposicion/Menu';
import { PantallaSesion } from '@/componentes/disposicion/PantallaSesion';
import { BotonIcono } from '@/componentes/ui/Boton';
import { tema } from '@/estilos/tema';
import { alternarMenu, alternarTema, mostrarMenuMovil, useMenu } from '@/lib/preferencias';
import { useSesion } from '@/lib/sesion';

const Contenido = styled.div<{ $contraido: boolean }>`
  min-height: 100dvh;
  margin-left: ${(p) => (p.$contraido ? 76 : 230)}px;
  transition: margin-left 200ms;
  ${tema.movil} {
    margin-left: 0;
  }
`;

const Cabecera = styled.header`
  position: sticky;
  top: 0;
  z-index: 30;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 10px 24px;
  background: ${tema.color.superficie};
  border-bottom: 1px solid ${tema.color.borde};
  .movil {
    display: none;
  }
  ${tema.movil} {
    padding: 10px 12px;
    .movil {
      display: inline-grid;
    }
    .escritorio {
      display: none;
    }
  }
`;

const Persona = styled.div`
  margin-left: auto;
  min-width: 0;
  text-align: right;
  line-height: 1.3;
  strong,
  span {
    display: block;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  span {
    font-size: 12px;
    color: ${tema.color.textoSuave};
  }
`;

const Principal = styled.main`
  max-width: 1280px;
  margin: 0 auto;
  padding: 24px;
  ${tema.movil} {
    padding: 16px;
  }
`;

export default function DisposicionPrivada({ children }: { children: ReactNode }) {
  const router = useRouter();
  const { estado, perfil } = useSesion();
  const contraido = useMenu((s) => s.contraido);
  const destino = estado === 'anonima' ? '/login' : perfil?.debe_cambiar_clave ? '/cambiar-clave' : null;

  useEffect(() => {
    if (destino) router.replace(destino);
  }, [destino, router]);

  if (!perfil || destino) return <PantallaSesion />;

  return (
    <>
      <Menu />
      <Contenido $contraido={contraido}>
        <Cabecera>
          <BotonIcono className="movil" etiqueta="Abrir menú" onClick={() => mostrarMenuMovil(true)}>
            <IconoMenu size={19} />
          </BotonIcono>
          <BotonIcono className="escritorio" etiqueta={contraido ? 'Ampliar menú' : 'Contraer menú'} onClick={alternarMenu}>
            <PanelLeft size={19} />
          </BotonIcono>
          <Persona>
            <strong>{perfil.nombre}</strong>
            <span>{perfil.rol_nombre}</span>
          </Persona>
          <BotonIcono etiqueta="Cambiar entre tema claro y oscuro" onClick={alternarTema}>
            <SunMoon size={19} />
          </BotonIcono>
        </Cabecera>
        <Principal>{children}</Principal>
      </Contenido>
    </>
  );
}
