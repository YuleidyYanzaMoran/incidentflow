'use client';

import { ChevronLeft, ChevronRight } from 'lucide-react';
import type { ReactNode } from 'react';
import styled from 'styled-components';
import { tema } from '@/estilos/tema';
import type { Pagina } from '@/lib/tipos';
import { BotonIcono } from './Boton';

const Marco = styled.div`
  background: ${tema.color.superficie};
  border: 1px solid ${tema.color.borde};
  border-radius: ${tema.radio.tarjeta};
  overflow-x: auto;

  table {
    width: 100%;
    border-collapse: collapse;
  }
  th,
  td {
    padding: 12px 16px;
    text-align: left;
    vertical-align: middle;
    overflow-wrap: anywhere;
  }
  th {
    color: ${tema.color.textoSuave};
    font-size: 12px;
    font-weight: 600;
    white-space: nowrap;
  }
  tbody tr {
    border-top: 1px solid ${tema.color.borde};
  }

  /* En móvil cada fila es una tarjeta y cada celda lleva el nombre de su columna. */
  ${tema.movil} {
    thead {
      display: none;
    }
    table,
    tbody,
    tr,
    td {
      display: block;
    }
    tr {
      padding: 10px 0;
    }
    td {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 16px;
      padding: 6px 16px;
    }
    td[data-columna]:not([data-columna=''])::before {
      content: attr(data-columna);
      flex-shrink: 0;
      color: ${tema.color.textoSuave};
      font-size: 12px;
    }
  }
`;

export function Tabla({ columnas, children }: { columnas: string[]; children: ReactNode }) {
  return (
    <Marco>
      <table>
        <thead>
          <tr>
            {columnas.map((c) => (
              <th key={c} scope="col">
                {c}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>{children}</tbody>
      </table>
    </Marco>
  );
}

/** Celda que en móvil muestra el nombre de su columna. */
export function Celda({ columna, children }: { columna: string; children: ReactNode }) {
  return <td data-columna={columna}>{children}</td>;
}

const Pie = styled.nav`
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 12px;
  color: ${tema.color.textoSuave};
  font-size: 13px;
`;

export function Paginacion({ pagina, alCambiar }: { pagina: Pagina<unknown>; alCambiar: (numero: number) => void }) {
  const { numero_pagina: actual, tamano, total } = pagina;
  const ultima = Math.max(1, Math.ceil(total / tamano));
  return (
    <Pie aria-label="Paginación">
      <span>
        {total} {total === 1 ? 'resultado' : 'resultados'} · página {actual} de {ultima}
      </span>
      <BotonIcono etiqueta="Página anterior" disabled={actual <= 1} onClick={() => alCambiar(actual - 1)}>
        <ChevronLeft size={18} />
      </BotonIcono>
      <BotonIcono etiqueta="Página siguiente" disabled={actual >= ultima} onClick={() => alCambiar(actual + 1)}>
        <ChevronRight size={18} />
      </BotonIcono>
    </Pie>
  );
}
