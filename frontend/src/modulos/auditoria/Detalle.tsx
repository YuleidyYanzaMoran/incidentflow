'use client';

import styled from 'styled-components';
import { Resultado } from '@/componentes/ui/Estados';
import { Modal } from '@/componentes/ui/Modal';
import { Insignia } from '@/componentes/ui/Superficies';
import { Celda, Tabla } from '@/componentes/ui/Tabla';
import { tema } from '@/estilos/tema';
import { formatearFecha, legible } from '@/lib/formato';
import { ACCIONES, CATEGORIAS, NIVELES, useTraza, type Cambio, type Evento } from './datos';

const Contenido = styled.div`
  display: grid;
  gap: 24px;
  h3 {
    margin-bottom: 12px;
    font-size: 15px;
  }
`;

const Bloque = styled.article`
  display: grid;
  gap: 8px;
  & + & {
    margin-top: 16px;
    padding-top: 16px;
    border-top: 1px solid ${tema.color.borde};
  }
  small {
    color: ${tema.color.textoSuave};
    overflow-wrap: anywhere;
  }
  pre {
    max-height: 240px;
    padding: 12px;
    overflow: auto;
    border-radius: ${tema.radio.medio};
    background: ${tema.color.fondo};
    font-size: 12px;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }
`;

export type Registro = { tipo: 'cambio'; cambio: Cambio } | { tipo: 'evento'; evento: Evento };

/** Todo lo que ocurrió en la misma petición. Lo que no nació de una petición se muestra solo. */
export function Detalle({ registro, alCerrar }: { registro: Registro; alCerrar: () => void }) {
  const traza = registro.tipo === 'cambio' ? registro.cambio.traza_id : registro.evento.traza_id;
  return (
    <Modal titulo="Detalle" ancho={820} alCerrar={alCerrar}>
      {traza ? (
        <DetalleTraza id={traza} />
      ) : registro.tipo === 'cambio' ? (
        <DetalleCambio cambio={registro.cambio} />
      ) : (
        <DetalleEvento evento={registro.evento} />
      )}
    </Modal>
  );
}

function DetalleTraza({ id }: { id: string }) {
  const traza = useTraza(id);
  return (
    <Resultado consulta={traza}>
      {({ eventos, cambios }) => (
        <Contenido>
          <small>Traza {id}</small>
          {eventos.length > 0 && (
            <section>
              <h3>Eventos</h3>
              {eventos.map((e) => (
                <DetalleEvento key={e.id} evento={e} />
              ))}
            </section>
          )}
          {cambios.length > 0 && (
            <section>
              <h3>Cambios en los datos</h3>
              {cambios.map((c) => (
                <DetalleCambio key={c.id} cambio={c} />
              ))}
            </section>
          )}
        </Contenido>
      )}
    </Resultado>
  );
}

function mostrar(valor: unknown): string {
  if (valor === null || valor === undefined || valor === '') return '—';
  if (typeof valor === 'boolean') return valor ? 'Sí' : 'No';
  return typeof valor === 'object' ? JSON.stringify(valor) : String(valor);
}

function DetalleCambio({ cambio: c }: { cambio: Cambio }) {
  const antes = c.valores_antes ?? {};
  const despues = c.valores_despues ?? {};
  const campos = [...new Set([...Object.keys(antes), ...Object.keys(despues)])].filter(
    (campo) => mostrar(antes[campo]) !== mostrar(despues[campo]),
  );
  return (
    <Bloque>
      <div>
        <Insignia $tono={ACCIONES[c.accion].tono}>{ACCIONES[c.accion].texto}</Insignia>{' '}
        <strong>
          {c.esquema}.{c.tabla}
        </strong>
      </div>
      <small>
        Registro {c.registro_id} · {c.correo ?? 'Sistema'} · {formatearFecha(c.fecha)}
      </small>
      {campos.length > 0 && (
        <Tabla columnas={['Campo', 'Antes', 'Después']}>
          {campos.map((campo) => (
            <tr key={campo}>
              <Celda columna="Campo">{legible(campo)}</Celda>
              <Celda columna="Antes">{mostrar(antes[campo])}</Celda>
              <Celda columna="Después">{mostrar(despues[campo])}</Celda>
            </tr>
          ))}
        </Tabla>
      )}
    </Bloque>
  );
}

function DetalleEvento({ evento: e }: { evento: Evento }) {
  const datos = [
    CATEGORIAS[e.categoria],
    e.metodo && `${e.metodo} ${e.ruta}`,
    e.codigo_estado && `respuesta ${e.codigo_estado}`,
    e.duracion_ms !== null && `${e.duracion_ms} ms`,
    e.correo ?? 'Sin usuario',
    e.ip,
    formatearFecha(e.fecha),
  ];
  return (
    <Bloque>
      <div>
        <Insignia $tono={NIVELES[e.nivel].tono}>{NIVELES[e.nivel].texto}</Insignia> <strong>{e.mensaje}</strong>
      </div>
      <small>{datos.filter(Boolean).join(' · ')}</small>
      {e.detalle && <pre>{e.detalle}</pre>}
      {e.cuerpo_peticion && <pre>{e.cuerpo_peticion}</pre>}
    </Bloque>
  );
}
