'use client';

import type { ReactNode } from 'react';
import styled from 'styled-components';
import { colorDeTono, suave, tema, type Tono } from '@/estilos/tema';

export const Tarjeta = styled.section`
  padding: 24px;
  background: ${tema.color.superficie};
  border: 1px solid ${tema.color.borde};
  border-radius: ${tema.radio.tarjeta};
  min-width: 0;
  h2 {
    font-size: 16px;
    margin-bottom: 16px;
  }
  ${tema.movil} {
    padding: 16px;
  }
`;

export const Insignia = styled.span<{ $tono?: Tono }>`
  display: inline-flex;
  align-items: center;
  padding: 2px 9px;
  border: 1px solid ${(p) => suave(colorDeTono[p.$tono ?? 'neutro'], 30)};
  border-radius: ${tema.radio.chico};
  background: ${(p) => suave(colorDeTono[p.$tono ?? 'neutro'])};
  color: ${(p) => colorDeTono[p.$tono ?? 'neutro']};
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
`;

const Cabecera = styled.header`
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 20px;
  h1 {
    font-size: 24px;
    overflow-wrap: anywhere;
  }
  p {
    color: ${tema.color.textoSuave};
  }
`;

export function EncabezadoPagina({ titulo, detalle, children }: { titulo: string; detalle?: string; children?: ReactNode }) {
  return (
    <Cabecera>
      <div>
        <h1>{titulo}</h1>
        {detalle && <p>{detalle}</p>}
      </div>
      {children}
    </Cabecera>
  );
}

export const Filtros = styled.div`
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
  align-items: end;
  gap: 12px;
  margin-bottom: 16px;
`;

export const Acciones = styled.div`
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
`;

const BarraPestanas = styled.div`
  display: flex;
  gap: 4px;
  margin-bottom: 20px;
  border-bottom: 1px solid ${tema.color.borde};
  overflow-x: auto;
`;

const Pestana = styled.button`
  padding: 10px 16px;
  background: none;
  border: 0;
  border-bottom: 2px solid transparent;
  color: ${tema.color.textoSuave};
  font-weight: 600;
  white-space: nowrap;
  &:focus-visible {
    outline-offset: -2px;
  }
  &[aria-pressed='true'] {
    color: ${tema.color.primario};
    border-color: ${tema.color.primario};
  }
`;

interface PropsPestanas<T extends string> {
  opciones: { valor: T; texto: string }[];
  valor: T;
  alCambiar: (valor: T) => void;
}

export function Pestanas<T extends string>({ opciones, valor, alCambiar }: PropsPestanas<T>) {
  return (
    <BarraPestanas>
      {opciones.map((o) => (
        <Pestana key={o.valor} type="button" aria-pressed={o.valor === valor} onClick={() => alCambiar(o.valor)}>
          {o.texto}
        </Pestana>
      ))}
    </BarraPestanas>
  );
}
