'use client';

import { Plus, Search } from 'lucide-react';
import Link from 'next/link';
import { useRouter, useSearchParams } from 'next/navigation';
import { Suspense, useState } from 'react';
import styled from 'styled-components';
import { Boton } from '@/componentes/ui/Boton';
import { Campo, Entrada, Selector } from '@/componentes/ui/Campos';
import { Cargando, EstadoVacio, Resultado } from '@/componentes/ui/Estados';
import { EncabezadoPagina, Filtros, Insignia } from '@/componentes/ui/Superficies';
import { Celda, Paginacion, Tabla } from '@/componentes/ui/Tabla';
import { tema } from '@/estilos/tema';
import { formatearFecha } from '@/lib/formato';
import { RequiereModulo, usePermiso } from '@/modulos/auth/permisos';
import { ESTADOS, PRIORIDADES, useIncidencias, useResponsables } from '@/modulos/incidencias/datos';
import { FormularioIncidencia } from '@/modulos/incidencias/FormularioIncidencia';

const Titulo = styled(Link)`
  font-weight: 600;
  color: ${tema.color.titulo};
  &:hover {
    color: ${tema.color.primario};
  }
`;

const Busqueda = styled.form`
  display: flex;
  align-items: end;
  gap: 8px;
  > div {
    flex: 1;
  }
`;

const COLUMNAS = ['N.º', 'Título', 'Prioridad', 'Estado', 'Responsable', 'Registrada'];

export default function PaginaIncidencias() {
  return (
    <RequiereModulo modulo="incidencias">
      <Suspense fallback={<Cargando />}>
        <Listado />
      </Suspense>
    </RequiereModulo>
  );
}

function Listado() {
  const router = useRouter();
  const url = useSearchParams();
  const puedeCrear = usePermiso('incidencias', 'escritura');
  const veResponsables = usePermiso('incidencias.asignacion');
  const [creando, setCreando] = useState(false);

  const valor = (nombre: string) => url.get(nombre) ?? '';
  const texto = valor('texto');
  const incidencias = useIncidencias({
    texto,
    prioridad: valor('prioridad'),
    estado: valor('estado'),
    responsable: valor('responsable'),
    orden: valor('orden'),
    pagina: Number(valor('pagina')) || 1,
  });
  const responsables = useResponsables(veResponsables);

  // Los filtros viven en la URL: se conservan al volver del detalle y se pueden compartir.
  function filtrar(nombre: string, nuevo: string) {
    const parametros = new URLSearchParams(url);
    if (nuevo) parametros.set(nombre, nuevo);
    else parametros.delete(nombre);
    if (nombre !== 'pagina') parametros.delete('pagina');
    router.replace(`/incidencias?${parametros}`, { scroll: false });
  }

  return (
    <>
      <EncabezadoPagina titulo="Incidencias">
        {puedeCrear && (
          <Boton onClick={() => setCreando(true)}>
            <Plus size={17} aria-hidden /> Nueva incidencia
          </Boton>
        )}
      </EncabezadoPagina>

      <Filtros>
        <Busqueda
          key={texto}
          role="search"
          onSubmit={(evento) => {
            evento.preventDefault();
            filtrar('texto', String(new FormData(evento.currentTarget).get('texto')).trim());
          }}
        >
          <Campo etiqueta="Buscar">
            <Entrada type="search" name="texto" defaultValue={texto} placeholder="Título, descripción o número" />
          </Campo>
          <Boton type="submit" variante="secundario" aria-label="Buscar">
            <Search size={17} aria-hidden />
          </Boton>
        </Busqueda>
        <Campo etiqueta="Estado">
          <Selector value={valor('estado')} onChange={(e) => filtrar('estado', e.target.value)}>
            <option value="">Todos</option>
            {Object.entries(ESTADOS).map(([codigo, e]) => (
              <option key={codigo} value={codigo}>
                {e.texto}
              </option>
            ))}
          </Selector>
        </Campo>
        <Campo etiqueta="Prioridad">
          <Selector value={valor('prioridad')} onChange={(e) => filtrar('prioridad', e.target.value)}>
            <option value="">Todas</option>
            {Object.entries(PRIORIDADES).map(([codigo, p]) => (
              <option key={codigo} value={codigo}>
                {p.texto}
              </option>
            ))}
          </Selector>
        </Campo>
        {veResponsables && (
          <Campo etiqueta="Responsable">
            <Selector value={valor('responsable')} onChange={(e) => filtrar('responsable', e.target.value)}>
              <option value="">Todos</option>
              <option value="ninguno">Sin asignar</option>
              {responsables.data?.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.nombre}
                </option>
              ))}
            </Selector>
          </Campo>
        )}
        <Campo etiqueta="Orden">
          <Selector value={valor('orden')} onChange={(e) => filtrar('orden', e.target.value)}>
            <option value="">Más recientes</option>
            <option value="antiguas">Más antiguas</option>
            <option value="prioridad">Mayor prioridad</option>
          </Selector>
        </Campo>
      </Filtros>

      <Resultado consulta={incidencias}>
        {(pagina) =>
          pagina.elementos.length === 0 ? (
            <EstadoVacio titulo="No hay incidencias para mostrar" detalle="Pruebe con otros filtros o registre una nueva." />
          ) : (
            <>
              <Tabla columnas={COLUMNAS}>
                {pagina.elementos.map((i) => (
                  <tr key={i.id}>
                    <Celda columna="N.º">#{i.numero}</Celda>
                    <Celda columna="Título">
                      <Titulo href={`/incidencias/${i.id}`}>{i.titulo}</Titulo>
                    </Celda>
                    <Celda columna="Prioridad">
                      <Insignia $tono={PRIORIDADES[i.prioridad].tono}>{PRIORIDADES[i.prioridad].texto}</Insignia>
                    </Celda>
                    <Celda columna="Estado">
                      <Insignia $tono={ESTADOS[i.estado].tono}>{ESTADOS[i.estado].texto}</Insignia>
                    </Celda>
                    <Celda columna="Responsable">{i.responsable?.nombre ?? 'Sin asignar'}</Celda>
                    <Celda columna="Registrada">{formatearFecha(i.fecha_registro)}</Celda>
                  </tr>
                ))}
              </Tabla>
              <Paginacion pagina={pagina} alCambiar={(n) => filtrar('pagina', n > 1 ? String(n) : '')} />
            </>
          )
        }
      </Resultado>

      {creando && (
        <FormularioIncidencia alCerrar={() => setCreando(false)} alGuardar={(i) => router.push(`/incidencias/${i.id}`)} />
      )}
    </>
  );
}
