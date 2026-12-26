'use client';

import type { UseQueryResult } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import styled, { keyframes } from 'styled-components';
import { tema } from '@/estilos/tema';
import { mensajeDeError } from '@/lib/api';
import { Boton } from './Boton';

const Centro = styled.div`
  display: grid;
  justify-items: center;
  align-content: center;
  gap: 10px;
  min-height: 220px;
  padding: 32px 16px;
  text-align: center;
  color: ${tema.color.textoSuave};
  strong {
    color: ${tema.color.titulo};
    font-size: 16px;
  }
`;

const girar = keyframes`
  to { transform: rotate(360deg); }
`;

const Rueda = styled.span`
  width: 28px;
  height: 28px;
  border: 3px solid ${tema.color.borde};
  border-top-color: ${tema.color.primario};
  border-radius: 50%;
  animation: ${girar} 0.8s linear infinite;
`;

export function Cargando({ texto = 'Cargando…' }: { texto?: string }) {
  return (
    <Centro role="status">
      <Rueda aria-hidden />
      {texto}
    </Centro>
  );
}

export function EstadoVacio({ titulo, detalle, children }: { titulo: string; detalle?: string; children?: ReactNode }) {
  return (
    <Centro>
      <strong>{titulo}</strong>
      {detalle && <p>{detalle}</p>}
      {children}
    </Centro>
  );
}

export function EstadoError({ error, reintentar }: { error: unknown; reintentar: () => void }) {
  return (
    <Centro role="alert">
      <strong>No se pudo cargar</strong>
      <p>{mensajeDeError(error)}</p>
      <Boton variante="secundario" onClick={reintentar}>
        Reintentar
      </Boton>
    </Centro>
  );
}

/** Muestra la carga o el error de una consulta y, cuando hay datos, su contenido. */
export function Resultado<T>({ consulta, children }: { consulta: UseQueryResult<T>; children: (datos: T) => ReactNode }) {
  if (consulta.data !== undefined) return children(consulta.data);
  if (consulta.isError) return <EstadoError error={consulta.error} reintentar={() => void consulta.refetch()} />;
  return <Cargando />;
}
