'use client';

import styled from 'styled-components';
import { Resultado } from '@/componentes/ui/Estados';
import { Tarjeta } from '@/componentes/ui/Superficies';
import { tema } from '@/estilos/tema';
import { formatearFecha, legible } from '@/lib/formato';
import { ESTADOS, PRIORIDADES, useHistorial, type CambioHistorial, type Estado, type Prioridad } from './datos';

const Linea = styled.ol`
  display: grid;
  gap: 18px;
  li {
    padding-left: 16px;
    border-left: 2px solid ${tema.color.borde};
    overflow-wrap: anywhere;
  }
  small {
    color: ${tema.color.textoSuave};
  }
  del,
  ins {
    text-decoration: none;
    white-space: pre-wrap;
  }
  del {
    color: ${tema.color.textoSuave};
  }
  ins {
    color: ${tema.color.titulo};
    font-weight: 500;
  }
`;

const CAMPOS: Record<string, string> = {
  titulo: 'el título',
  descripcion: 'la descripción',
  prioridad: 'la prioridad',
  responsable: 'el responsable',
  estado: 'el estado',
  fecha_resolucion: 'la fecha de resolución',
};

function mostrar(campo: string, valor: string | null): string {
  if (!valor) return campo === 'responsable' ? 'sin asignar' : 'vacío';
  if (campo === 'estado') return ESTADOS[valor as Estado]?.texto ?? valor;
  if (campo === 'prioridad') return PRIORIDADES[valor as Prioridad]?.texto ?? valor;
  return campo === 'fecha_resolucion' ? formatearFecha(valor) : valor;
}

function Cambio({ cambio: c }: { cambio: CambioHistorial }) {
  if (c.campo) {
    return (
      <>
        <p>
          <strong>{c.usuario.nombre}</strong> cambió {CAMPOS[c.campo] ?? legible(c.campo)}
        </p>
        <p>
          <del>{mostrar(c.campo, c.valor_anterior)}</del> → <ins>{mostrar(c.campo, c.valor_nuevo)}</ins>
        </p>
      </>
    );
  }
  return (
    <p>
      <strong>{c.usuario.nombre}</strong> {c.accion === 'creacion' ? 'registró la incidencia' : 'eliminó la incidencia'}
    </p>
  );
}

export function Historial({ incidenciaId }: { incidenciaId: string }) {
  const historial = useHistorial(incidenciaId);
  return (
    <Tarjeta>
      <h2>Historial</h2>
      <Resultado consulta={historial}>
        {(cambios) => (
          <Linea>
            {cambios.map((c, posicion) => (
              <li key={posicion}>
                <Cambio cambio={c} />
                <small>{formatearFecha(c.fecha)}</small>
              </li>
            ))}
          </Linea>
        )}
      </Resultado>
    </Tarjeta>
  );
}
