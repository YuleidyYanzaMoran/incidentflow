'use client';

import { ChevronDown, KeyRound, LogOut, MonitorSmartphone, type LucideIcon } from 'lucide-react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useState } from 'react';
import styled, { css } from 'styled-components';
import { suave, tema } from '@/estilos/tema';
import { alternarMenu, mostrarMenuMovil, useMenu } from '@/lib/preferencias';
import { cerrarSesion, useSesion } from '@/lib/sesion';
import type { ModuloMenu } from '@/modulos/auth/tipos';
import { Marca } from './Marca';
import { iconoDe, PANTALLAS } from './navegacion';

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

const BotonGrupo = styled.button<{ $contraido: boolean }>`
  ${estiloOpcion}
  .flecha {
    margin-left: auto;
    transition: transform 200ms;
  }
  &[aria-expanded='true'] .flecha {
    transform: rotate(180deg);
  }
  &[data-activo='true'] {
    color: ${tema.color.primario};
  }
  @media (min-width: 769px) {
    .flecha {
      display: ${(p) => (p.$contraido ? 'none' : 'block')};
    }
  }
`;

const Submenu = styled.div`
  display: grid;
  gap: 4px;
  margin-left: 22px;
  padding-left: 8px;
  border-left: 1px solid ${tema.color.borde};
`;

const BotonMenu = styled.button<{ $contraido: boolean }>`
  ${estiloOpcion}
  color: ${tema.color.peligro};
`;

interface Opcion {
  ruta: string;
  Icono: LucideIcon;
  texto: string;
}

const enRuta = (actual: string, destino: string) => actual === destino || actual.startsWith(`${destino}/`);

export function Menu() {
  const ruta = usePathname();
  const { contraido, abiertoEnMovil } = useMenu();
  const modulos = useSesion((s) => s.perfil?.modulos) ?? [];
  // Lo que el usuario abrió o cerró. Si no tocó un grupo, se abre el de la pantalla actual.
  const [grupos, setGrupos] = useState<Record<string, boolean>>({});
  const cerrar = () => mostrarMenuMovil(false);

  const visibles = modulos.filter((m) => PANTALLAS[m.codigo]).toSorted((a, b) => a.posicion - b.posicion);
  const codigos = new Set(visibles.map((m) => m.codigo));
  // Si no puede ver el módulo que lo agrupa, la opción aparece suelta.
  const raices = visibles.filter((m) => !m.padre || !codigos.has(m.padre));
  const personales = [
    { ruta: '/mis-sesiones', Icono: MonitorSmartphone, texto: 'Mis sesiones' },
    { ruta: '/cambiar-clave', Icono: KeyRound, texto: 'Cambiar contraseña' },
  ];

  const enlace = ({ ruta: destino, Icono, texto }: Opcion) => (
    <Enlace
      key={destino}
      href={destino}
      $contraido={contraido}
      title={contraido ? texto : undefined}
      aria-label={texto}
      aria-current={enRuta(ruta, destino) ? 'page' : undefined}
      onClick={cerrar}
    >
      <Icono size={18} aria-hidden />
      <span>{texto}</span>
    </Enlace>
  );

  const opcion = (m: ModuloMenu) => enlace({ ruta: PANTALLAS[m.codigo]!, Icono: iconoDe(m.icono), texto: m.nombre });

  function grupo(m: ModuloMenu, hijos: ModuloMenu[]) {
    const Icono = iconoDe(m.icono);
    const activo = hijos.some((h) => enRuta(ruta, PANTALLAS[h.codigo]!));
    const abierto = grupos[m.codigo] ?? activo;
    // Contraído no hay sitio para el submenú (en móvil el menú siempre se muestra completo).
    const soloIconos = contraido && !abiertoEnMovil;
    return (
      <div key={m.codigo}>
        <BotonGrupo
          type="button"
          $contraido={contraido}
          title={contraido ? m.nombre : undefined}
          aria-label={m.nombre}
          aria-expanded={abierto && !soloIconos}
          data-activo={activo}
          onClick={() => {
            if (soloIconos) alternarMenu();
            setGrupos({ ...grupos, [m.codigo]: soloIconos || !abierto });
          }}
        >
          <Icono size={18} aria-hidden />
          <span>{m.nombre}</span>
          <ChevronDown className="flecha" size={16} aria-hidden />
        </BotonGrupo>
        {abierto && !soloIconos && <Submenu>{hijos.map(opcion)}</Submenu>}
      </div>
    );
  }

  return (
    <>
      {abiertoEnMovil && <Velo onClick={cerrar} />}
      <Barra $contraido={contraido} $abierto={abiertoEnMovil}>
        <Link href="/" aria-label="Inicio" onClick={cerrar}>
          <Marca soloIcono={contraido && !abiertoEnMovil} />
        </Link>
        <nav aria-label="Principal">
          {raices.map((m) => {
            const hijos = visibles.filter((h) => h.padre === m.codigo);
            return hijos.length > 0 ? grupo(m, hijos) : opcion(m);
          })}
        </nav>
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
