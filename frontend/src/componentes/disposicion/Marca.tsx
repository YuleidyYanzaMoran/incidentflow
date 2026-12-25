'use client';

import { Zap } from 'lucide-react';
import styled from 'styled-components';
import { suave, tema } from '@/estilos/tema';

const Contenedor = styled.span`
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: ${tema.color.titulo};
  font-size: 17px;
  font-weight: 700;
  span {
    display: grid;
    place-items: center;
    width: 36px;
    height: 36px;
    border-radius: ${tema.radio.grande};
    background: ${suave(tema.color.primario, 16)};
    color: ${tema.color.primario};
  }
`;

export function Marca({ soloIcono = false }: { soloIcono?: boolean }) {
  return (
    <Contenedor>
      <span>
        <Zap size={20} aria-hidden />
      </span>
      {!soloIcono && 'IncidentFlow'}
    </Contenedor>
  );
}
