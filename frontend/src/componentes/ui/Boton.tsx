'use client';

import type { ButtonHTMLAttributes } from 'react';
import styled, { css } from 'styled-components';
import { suave, tema } from '@/estilos/tema';

type Variante = 'primario' | 'secundario' | 'peligro' | 'fantasma';

const variantes: Record<Variante, ReturnType<typeof css>> = {
  primario: css`
    background: ${tema.color.primario};
    color: ${tema.color.sobrePrimario};
    &:hover:not(:disabled) {
      background: ${tema.color.primarioFuerte};
    }
  `,
  secundario: css`
    background: ${tema.color.superficieAlta};
    border-color: ${tema.color.borde};
    &:hover:not(:disabled) {
      border-color: ${tema.color.bordeFuerte};
    }
  `,
  peligro: css`
    background: ${tema.color.peligroFondo};
    color: #fff;
    &:hover:not(:disabled) {
      filter: brightness(0.9);
    }
  `,
  fantasma: css`
    background: transparent;
    color: ${tema.color.textoSuave};
    &:hover:not(:disabled) {
      background: ${tema.color.superficieAlta};
      color: ${tema.color.texto};
    }
  `,
};

export const estiloBoton = css<{ $variante?: Variante; $ancho?: boolean }>`
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 38px;
  padding: 8px 16px;
  border: 1px solid transparent;
  border-radius: ${tema.radio.grande};
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  transition: background 150ms, border-color 150ms, color 150ms;
  ${(p) => p.$ancho && 'width: 100%;'}
  ${(p) => variantes[p.$variante ?? 'primario']}
  &:disabled {
    opacity: 0.55;
    cursor: not-allowed;
  }
`;

const Estilo = styled.button<{ $variante?: Variante; $ancho?: boolean }>`
  ${estiloBoton}
`;

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variante?: Variante;
  ancho?: boolean;
  ocupado?: boolean;
}

export function Boton({ variante, ancho, ocupado = false, disabled, type = 'button', children, ...resto }: Props) {
  return (
    <Estilo $variante={variante} $ancho={ancho} type={type} disabled={disabled || ocupado} aria-busy={ocupado} {...resto}>
      {ocupado ? 'Un momento…' : children}
    </Estilo>
  );
}

const EstiloIcono = styled.button<{ $peligro?: boolean }>`
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  background: transparent;
  border: 0;
  border-radius: ${tema.radio.medio};
  color: ${tema.color.textoSuave};
  &:hover:not(:disabled) {
    color: ${(p) => (p.$peligro ? tema.color.peligro : tema.color.primario)};
    background: ${(p) => suave(p.$peligro ? tema.color.peligro : tema.color.primario)};
  }
  &:disabled {
    opacity: 0.4;
    cursor: not-allowed;
  }
`;

interface PropsIcono extends ButtonHTMLAttributes<HTMLButtonElement> {
  /** Qué hace el botón: lo leen los lectores de pantalla y aparece al pasar el cursor. */
  etiqueta: string;
  peligro?: boolean;
}

export function BotonIcono({ etiqueta, peligro, type = 'button', ...resto }: PropsIcono) {
  return <EstiloIcono $peligro={peligro} type={type} aria-label={etiqueta} title={etiqueta} {...resto} />;
}
