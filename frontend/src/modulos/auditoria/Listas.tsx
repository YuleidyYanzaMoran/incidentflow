'use client';

import { Eye, UserSearch, X } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import styled from 'styled-components';
import { Boton, BotonIcono } from '@/componentes/ui/Boton';
import { Campo, Entrada, Selector } from '@/componentes/ui/Campos';
import { EstadoVacio, Resultado } from '@/componentes/ui/Estados';
import { Filtros, Insignia } from '@/componentes/ui/Superficies';
import { Celda, Paginacion, Tabla } from '@/componentes/ui/Tabla';
import { formatearFecha } from '@/lib/formato';
import { ACCIONES, CATEGORIAS, NIVELES, useCambios, useEventos, type Filtro } from './datos';
import { Detalle, type Registro } from './Detalle';

const Botones = styled.div`
  display: flex;
  justify-content: flex-end;
`;

const Aviso = styled.div`
  margin-bottom: 12px;
`;

/** Persona por la que se filtra. Se conserva al pasar de cambios a eventos. */
export interface Persona {
  id: string;
  correo: string;
}

interface Props {
  persona: Persona | null;
  alElegirPersona: (persona: Persona | null) => void;
}

/** Filtros y página de una lista. Cambiar cualquier filtro vuelve a la primera página. */
function useFiltro(persona: Persona | null) {
  const [aplicado, setAplicado] = useState<{ filtro: Filtro; pagina: number; persona?: string }>({ filtro: {}, pagina: 1 });
  const filtro: Filtro = persona ? { ...aplicado.filtro, usuario_id: persona.id } : aplicado.filtro;
  return {
    filtro,
    pagina: aplicado.persona === persona?.id ? aplicado.pagina : 1,
    aplicar: (nuevo: Filtro) => setAplicado({ filtro: nuevo, pagina: 1, persona: persona?.id }),
    irA: (pagina: number) => setAplicado({ ...aplicado, pagina, persona: persona?.id }),
  };
}

function BarraFiltros({ persona, alElegirPersona, alAplicar, children }: Props & { alAplicar: (f: Filtro) => void; children: ReactNode }) {
  return (
    <>
      <form
        onSubmit={(evento) => {
          evento.preventDefault();
          const filtro: Filtro = {};
          for (const [nombre, valor] of new FormData(evento.currentTarget)) {
            const texto = String(valor).trim();
            if (!texto) continue;
            // El campo da la hora local; la API la espera con su zona horaria.
            filtro[nombre] = nombre === 'desde' || nombre === 'hasta' ? new Date(texto).toISOString() : texto;
          }
          alAplicar(filtro);
        }}
      >
        <Filtros>
          {children}
          <Campo etiqueta="Desde">
            <Entrada type="datetime-local" name="desde" />
          </Campo>
          <Campo etiqueta="Hasta">
            <Entrada type="datetime-local" name="hasta" />
          </Campo>
          <Boton type="submit" variante="secundario">
            Filtrar
          </Boton>
        </Filtros>
      </form>
      {persona && (
        <Aviso>
          <Insignia $tono="primario">Solo {persona.correo}</Insignia>
          <BotonIcono etiqueta="Ver a todos los usuarios" onClick={() => alElegirPersona(null)}>
            <X size={16} />
          </BotonIcono>
        </Aviso>
      )}
    </>
  );
}

function BotonesFila({ registro, ver, elegir }: { registro: Registro; ver: (r: Registro) => void; elegir: (p: Persona) => void }) {
  const { usuario_id: id, correo } = registro.tipo === 'cambio' ? registro.cambio : registro.evento;
  return (
    <Botones>
      {id && (
        <BotonIcono etiqueta="Ver solo este usuario" onClick={() => elegir({ id, correo: correo ?? id })}>
          <UserSearch size={17} />
        </BotonIcono>
      )}
      <BotonIcono etiqueta="Ver detalle" onClick={() => ver(registro)}>
        <Eye size={17} />
      </BotonIcono>
    </Botones>
  );
}

const VACIO = <EstadoVacio titulo="No hay registros para mostrar" detalle="Pruebe con otros filtros." />;

export function Cambios({ persona, alElegirPersona }: Props) {
  const { filtro, pagina, aplicar, irA } = useFiltro(persona);
  const cambios = useCambios(filtro, pagina);
  const [abierto, setAbierto] = useState<Registro | null>(null);
  return (
    <>
      <BarraFiltros persona={persona} alElegirPersona={alElegirPersona} alAplicar={aplicar}>
        <Campo etiqueta="Tabla">
          <Entrada name="tabla" placeholder="Nombre exacto, p. ej. usuarios" />
        </Campo>
        <Campo etiqueta="Acción">
          <Selector name="accion">
            <option value="">Todas</option>
            {Object.entries(ACCIONES).map(([codigo, a]) => (
              <option key={codigo} value={codigo}>
                {a.texto}
              </option>
            ))}
          </Selector>
        </Campo>
      </BarraFiltros>
      <Resultado consulta={cambios}>
        {(datos) =>
          datos.elementos.length === 0 ? (
            VACIO
          ) : (
            <>
              <Tabla columnas={['Fecha', 'Usuario', 'Acción', 'Tabla', '']}>
                {datos.elementos.map((c) => (
                  <tr key={c.id}>
                    <Celda columna="Fecha">{formatearFecha(c.fecha)}</Celda>
                    <Celda columna="Usuario">{c.correo ?? 'Sistema'}</Celda>
                    <Celda columna="Acción">
                      <Insignia $tono={ACCIONES[c.accion].tono}>{ACCIONES[c.accion].texto}</Insignia>
                    </Celda>
                    <Celda columna="Tabla">
                      {c.esquema}.{c.tabla}
                    </Celda>
                    <Celda columna="">
                      <BotonesFila registro={{ tipo: 'cambio', cambio: c }} ver={setAbierto} elegir={alElegirPersona} />
                    </Celda>
                  </tr>
                ))}
              </Tabla>
              <Paginacion pagina={datos} alCambiar={irA} />
            </>
          )
        }
      </Resultado>
      {abierto && <Detalle registro={abierto} alCerrar={() => setAbierto(null)} />}
    </>
  );
}

export function Eventos({ persona, alElegirPersona }: Props) {
  const { filtro, pagina, aplicar, irA } = useFiltro(persona);
  const eventos = useEventos(filtro, pagina);
  const [abierto, setAbierto] = useState<Registro | null>(null);
  return (
    <>
      <BarraFiltros persona={persona} alElegirPersona={alElegirPersona} alAplicar={aplicar}>
        <Campo etiqueta="Buscar">
          <Entrada type="search" name="texto" placeholder="Mensaje, correo o ruta" />
        </Campo>
        <Campo etiqueta="Categoría">
          <Selector name="categoria">
            <option value="">Todas</option>
            {Object.entries(CATEGORIAS).map(([codigo, texto]) => (
              <option key={codigo} value={codigo}>
                {texto}
              </option>
            ))}
          </Selector>
        </Campo>
        <Campo etiqueta="Nivel">
          <Selector name="nivel">
            <option value="">Todos</option>
            {Object.entries(NIVELES).map(([codigo, n]) => (
              <option key={codigo} value={codigo}>
                {n.texto}
              </option>
            ))}
          </Selector>
        </Campo>
      </BarraFiltros>
      <Resultado consulta={eventos}>
        {(datos) =>
          datos.elementos.length === 0 ? (
            VACIO
          ) : (
            <>
              <Tabla columnas={['Fecha', 'Usuario', 'Categoría', 'Nivel', 'Mensaje', '']}>
                {datos.elementos.map((e) => (
                  <tr key={e.id}>
                    <Celda columna="Fecha">{formatearFecha(e.fecha)}</Celda>
                    <Celda columna="Usuario">{e.correo ?? 'Sin usuario'}</Celda>
                    <Celda columna="Categoría">{CATEGORIAS[e.categoria]}</Celda>
                    <Celda columna="Nivel">
                      <Insignia $tono={NIVELES[e.nivel].tono}>{NIVELES[e.nivel].texto}</Insignia>
                    </Celda>
                    <Celda columna="Mensaje">{e.mensaje}</Celda>
                    <Celda columna="">
                      <BotonesFila registro={{ tipo: 'evento', evento: e }} ver={setAbierto} elegir={alElegirPersona} />
                    </Celda>
                  </tr>
                ))}
              </Tabla>
              <Paginacion pagina={datos} alCambiar={irA} />
            </>
          )
        }
      </Resultado>
      {abierto && <Detalle registro={abierto} alCerrar={() => setAbierto(null)} />}
    </>
  );
}
