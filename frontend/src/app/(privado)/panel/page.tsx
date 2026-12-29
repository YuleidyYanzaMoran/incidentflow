'use client';

import { CircleAlert, Clock, Inbox, UserX, type LucideIcon } from 'lucide-react';
import Link from 'next/link';
import styled from 'styled-components';
import { EstadoVacio, Resultado } from '@/componentes/ui/Estados';
import { EncabezadoPagina, Tarjeta } from '@/componentes/ui/Superficies';
import { colorDeTono, tema, type Tono } from '@/estilos/tema';
import { formatearHoras } from '@/lib/formato';
import { RequiereModulo } from '@/modulos/auth/permisos';
import { ESTADOS, PRIORIDADES, usePanel } from '@/modulos/incidencias/datos';

const Rejilla = styled.div<{ $minimo: number }>`
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(${(p) => p.$minimo}px, 100%), 1fr));
  align-items: start;
  gap: 16px;
  margin-bottom: 16px;
`;

const Cifra = styled(Tarjeta)<{ $tono: Tono }>`
  position: relative;
  color: ${tema.color.textoSuave};
  strong {
    display: block;
    margin-top: 6px;
    color: ${tema.color.titulo};
    font-size: 30px;
    line-height: 1.2;
  }
  svg {
    position: absolute;
    top: 20px;
    right: 20px;
    color: ${(p) => colorDeTono[p.$tono]};
  }
`;

const Barras = styled.ul`
  display: grid;
  gap: 14px;
  a {
    display: block;
    border-radius: ${tema.radio.chico};
    &:hover span:first-child {
      color: ${tema.color.primario};
    }
  }
`;

const Rotulo = styled.span`
  display: flex;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 5px;
`;

const Riel = styled.span`
  display: block;
  height: 8px;
  overflow: hidden;
  border-radius: 99px;
  background: ${tema.color.superficieAlta};
`;

const Relleno = styled.span<{ $tono: Tono }>`
  display: block;
  height: 100%;
  border-radius: 99px;
  background: ${(p) => colorDeTono[p.$tono]};
`;

interface Barra {
  texto: string;
  total: number;
  tono: Tono;
  filtro: string;
}

function Grafico({ titulo, barras, total }: { titulo: string; barras: Barra[]; total: number }) {
  return (
    <Tarjeta>
      <h2>{titulo}</h2>
      <Barras>
        {barras.map((b) => (
          <li key={b.filtro}>
            <Link href={`/incidencias?${b.filtro}`}>
              <Rotulo>
                <span>{b.texto}</span>
                <strong>{b.total}</strong>
              </Rotulo>
              <Riel aria-hidden>
                <Relleno $tono={b.tono} style={{ width: `${(b.total / total) * 100}%` }} />
              </Riel>
            </Link>
          </li>
        ))}
      </Barras>
    </Tarjeta>
  );
}

function Indicador({ texto, valor, tono, Icono }: { texto: string; valor: string | number; tono: Tono; Icono: LucideIcon }) {
  return (
    <Cifra $tono={tono}>
      <Icono size={22} aria-hidden />
      {texto}
      <strong>{valor}</strong>
    </Cifra>
  );
}

export default function PaginaPanel() {
  return (
    <RequiereModulo modulo="panel">
      <EncabezadoPagina titulo="Panel" detalle="Resumen de las incidencias." />
      <Contenido />
    </RequiereModulo>
  );
}

function Contenido() {
  const panel = usePanel();
  return (
    <Resultado consulta={panel}>
      {(p) =>
        p.total === 0 ? (
          <EstadoVacio titulo="Todavía no hay incidencias" detalle="Los indicadores aparecerán cuando se registre la primera." />
        ) : (
          <>
            <Rejilla $minimo={200}>
              <Indicador texto="Total" valor={p.total} tono="primario" Icono={Inbox} />
              <Indicador texto="Abiertas" valor={p.abiertas} tono="aviso" Icono={CircleAlert} />
              <Indicador texto="Sin asignar" valor={p.sin_asignar} tono="peligro" Icono={UserX} />
              <Indicador texto="Tiempo medio de resolución" valor={formatearHoras(p.horas_promedio_resolucion)} tono="exito" Icono={Clock} />
            </Rejilla>
            <Rejilla $minimo={300}>
              <Grafico
                titulo="Por estado"
                total={p.total}
                barras={p.por_estado.map((e) => ({ ...ESTADOS[e.clave], total: e.total, filtro: `estado=${e.clave}` }))}
              />
              <Grafico
                titulo="Por prioridad"
                total={p.total}
                barras={p.por_prioridad.map((x) => ({ ...PRIORIDADES[x.clave], total: x.total, filtro: `prioridad=${x.clave}` }))}
              />
              <Grafico
                titulo="Por responsable"
                total={p.total}
                barras={p.por_responsable.map((r) => ({
                  texto: r.responsable?.nombre ?? 'Sin asignar',
                  tono: r.responsable ? 'primario' : 'neutro',
                  total: r.total,
                  filtro: `responsable=${r.responsable?.id ?? 'ninguno'}`,
                }))}
              />
            </Rejilla>
          </>
        )
      }
    </Resultado>
  );
}
