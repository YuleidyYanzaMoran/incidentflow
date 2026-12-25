'use client';

import type { ReactNode } from 'react';
import styled from 'styled-components';
import { Tarjeta } from '@/componentes/ui/Superficies';
import { suave, tema } from '@/estilos/tema';
import { Marca } from './Marca';

const Fondo = styled.main`
  display: grid;
  place-items: center;
  min-height: 100dvh;
  padding: 24px 16px;
  background: radial-gradient(ellipse 70% 50% at 50% 0, ${suave(tema.color.primario, 14)}, transparent) ${tema.color.fondo};
`;

const Caja = styled(Tarjeta)`
  display: grid;
  gap: 18px;
  width: min(420px, 100%);
  padding: 32px 28px;
  box-shadow: ${tema.sombra};
  h1 {
    font-size: 21px;
  }
  .detalle {
    color: ${tema.color.textoSuave};
  }
`;

export const PieAcceso = styled.p`
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 8px 16px;
  font-size: 13px;
  a {
    color: ${tema.color.primario};
    &:hover {
      text-decoration: underline;
    }
  }
`;

export function TarjetaAcceso({ titulo, detalle, children }: { titulo: string; detalle?: string; children: ReactNode }) {
  return (
    <Fondo>
      <Caja>
        <Marca />
        <div>
          <h1>{titulo}</h1>
          {detalle && <p className="detalle">{detalle}</p>}
        </div>
        {children}
      </Caja>
    </Fondo>
  );
}
