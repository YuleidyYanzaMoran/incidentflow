'use client';

import { ChartColumn, KeyRound, LogOut, MonitorSmartphone, ScrollText, Settings, TicketCheck, Users, type LucideIcon } from 'lucide-react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import styled, { css } from 'styled-components';
import { suave, tema } from '@/estilos/tema';
import { mostrarMenuMovil, useMenu } from '@/lib/preferencias';
import { cerrarSesion, useSesion } from '@/lib/sesion';
import { Marca } from './Marca';

/** Módulos con pantalla propia. El nombre y el orden los define el superadministrador en Configuración. */
const PANTALLAS: Record<string, { ruta: string; Icono: LucideIcon }> = {
  incidencias: { ruta: '/incidencias', Icono: TicketCheck },
  panel: { ruta: '/panel', Icono: ChartColumn },
  usuarios: { ruta: '/usuarios', Icono: Users },
  auditoria: { ruta: '/auditoria', Icono: ScrollText },
  configuracion: { ruta: '/configuracion', Icono: Settings },
};

const Barra = styled.aside<{ $contraido: boolean; $abierto: boolean }>`
  position: fixed;
  inset: 0 auto 0 0;
  z-index: 50;
  display: flex;
  flex-direction: column;
  width: ${(p) => (p.$contraido ? 76 : 230)}px;
  padding: 18px 12px;
  background: ${tema.color.superficie};
  border-right: 1px solid ${tema.color.borde};
  overflow-y: auto;
  transition: width 200ms, transform 200ms, visibility 200ms;
  > a {
    padding: 4px 8px 20px;
  }
  nav {
    display: grid;
    gap: 4px;
  }
  footer {
    display: grid;
    gap: 4px;
    margin-top: auto;
    padding-top: 12px;
  }
  ${tema.movil} {
    width: 250px;
    visibility: ${(p) => (p.$abierto ? 'visible' : 'hidden')};
    transform: translateX(${(p) => (p.$abierto ? '0' : '-100%')});
  }
`;

const Velo = styled.div`
  display: none;
  ${tema.movil} {
    display: block;
    position: fixed;
    inset: 0;
    z-index: 40;
    background: ${tema.color.velo};
  }
`;

const estiloOpcion = css<{ $contraido: boolean }>`
  display: flex;
  align-items: center;
  gap: 12px;
  width: 100%;
  min-height: 42px;
  padding: 10px 14px;
  background: none;
  border: 0;
  border-radius: ${tema.radio.grande};
  color: ${tema.color.textoSuave};
  font-size: 13px;
  font-weight: 500;
  text-align: left;
  svg {
    flex-shrink: 0;
  }
  &:hover {
    background: ${tema.color.superficieAlta};
    color: ${tema.color.texto};
  }
  &[aria-current='page'] {
    background: ${suave(tema.color.primario)};
    color: ${tema.color.primario};
    box-shadow: inset 4px 0 0 ${tema.color.primario};
  }
  @media (min-width: 769px) {
    ${(p) => p.$contraido && 'justify-content: center; span { display: none; }'}
  }
`;

const Enlace = styled(Link).withConfig({ shouldForwardProp: (prop) => !prop.startsWith('$') })<{ $contraido: boolean }>`
  ${estiloOpcion}
`;

const BotonMenu = styled.button<{ $contraido: boolean }>`
  ${estiloOpcion}
  color: ${tema.color.peligro};
`;

export function Menu() {
  const ruta = usePathname();
  const { contraido, abiertoEnMovil } = useMenu();
  const modulos = useSesion((s) => s.perfil?.modulos) ?? [];
  const cerrar = () => mostrarMenuMovil(false);

  const opciones = [
    ...modulos
      .toSorted((a, b) => a.posicion - b.posicion)
      .flatMap((m) => (PANTALLAS[m.codigo] ? [{ ...PANTALLAS[m.codigo]!, texto: m.nombre }] : [])),
  ];
  const personales = [
    { ruta: '/mis-sesiones', Icono: MonitorSmartphone, texto: 'Mis sesiones' },
    { ruta: '/cambiar-clave', Icono: KeyRound, texto: 'Cambiar contraseña' },
  ];

  const enlace = ({ ruta: destino, Icono, texto }: (typeof personales)[number]) => (
    <Enlace
      key={destino}
      href={destino}
      $contraido={contraido}
      title={contraido ? texto : undefined}
      aria-label={texto}
      aria-current={ruta.startsWith(destino) ? 'page' : undefined}
      onClick={cerrar}
    >
      <Icono size={18} aria-hidden />
      <span>{texto}</span>
    </Enlace>
  );

  return (
    <>
      {abiertoEnMovil && <Velo onClick={cerrar} />}
      <Barra $contraido={contraido} $abierto={abiertoEnMovil}>
        <Link href="/" aria-label="Inicio" onClick={cerrar}>
          <Marca soloIcono={contraido && !abiertoEnMovil} />
        </Link>
        <nav aria-label="Principal">{opciones.map(enlace)}</nav>
        <footer>
          {personales.map(enlace)}
          <BotonMenu
            type="button"
            $contraido={contraido}
            aria-label="Cerrar sesión"
            title={contraido ? 'Cerrar sesión' : undefined}
            onClick={() => void cerrarSesion().catch(() => undefined)}
          >
            <LogOut size={18} aria-hidden />
            <span>Cerrar sesión</span>
          </BotonMenu>
        </footer>
      </Barra>
    </>
  );
}
