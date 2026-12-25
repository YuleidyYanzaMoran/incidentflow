'use client';

import { useState } from 'react';
import { Boton } from '@/componentes/ui/Boton';
import { AccionesFormulario, Campo, Entrada, Formulario, Mensaje, Selector } from '@/componentes/ui/Campos';
import { Modal } from '@/componentes/ui/Modal';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { aFechaLocal } from '@/lib/formato';
import { useResponsables, type Estado, type Incidencia } from './datos';

interface Props {
  incidencia: Incidencia;
  alCerrar: () => void;
}

export const useCambiarEstado = (incidencia: Incidencia, errorEnFormulario = false, alTerminar?: () => void) =>
  useAccion(
    (cambio: { estado: Estado; fecha_resolucion?: string }) =>
      api<Incidencia>(`/incidencias/${incidencia.id}/estado`, { metodo: 'PUT', cuerpo: cambio }),
    { invalidar: ['incidencias'], exito: 'Estado actualizado.', errorEnFormulario, alTerminar },
  );

export function ModalResolver({ incidencia, alCerrar }: Props) {
  const resolver = useCambiarEstado(incidencia, true, alCerrar);
  const [fecha, setFecha] = useState('');
  // La hora se toma al abrir; el backend vuelve a comprobar que no sea futura.
  const [maximo] = useState(() => aFechaLocal(new Date()));

  function enviar() {
    if (!fecha) return resolver.mutate({ estado: 'resuelta' });
    // El campo no tiene segundos: elegir el mismo minuto del registro no debe quedar "antes" de él.
    const registro = new Date(incidencia.fecha_registro);
    const elegida = new Date(fecha);
    const mismoMinuto = fecha === aFechaLocal(registro);
    resolver.mutate({ estado: 'resuelta', fecha_resolucion: mismoMinuto ? incidencia.fecha_registro : elegida.toISOString() });
  }

  return (
    <Modal titulo={`Resolver incidencia #${incidencia.numero}`} ancho={440} alCerrar={alCerrar}>
      <Formulario
        onSubmit={(evento) => {
          evento.preventDefault();
          enviar();
        }}
      >
        {resolver.error && <Mensaje>{mensajeDeError(resolver.error)}</Mensaje>}
        <Campo etiqueta="Fecha de resolución (opcional)" ayuda="Si la deja vacía, se usa la hora actual.">
          <Entrada
            type="datetime-local"
            min={aFechaLocal(new Date(incidencia.fecha_registro))}
            max={maximo}
            value={fecha}
            onChange={(e) => setFecha(e.target.value)}
          />
        </Campo>
        <AccionesFormulario>
          <Boton variante="fantasma" onClick={alCerrar}>
            Cancelar
          </Boton>
          <Boton type="submit" ocupado={resolver.isPending}>
            Resolver
          </Boton>
        </AccionesFormulario>
      </Formulario>
    </Modal>
  );
}

export function ModalAsignar({ incidencia, alCerrar }: Props) {
  const responsables = useResponsables(true);
  const [elegido, setElegido] = useState(incidencia.responsable?.id ?? '');
  const asignar = useAccion(
    () => api(`/incidencias/${incidencia.id}/asignacion`, { metodo: 'PUT', cuerpo: { responsable_id: elegido || null } }),
    { invalidar: ['incidencias'], exito: 'Responsable actualizado.', errorEnFormulario: true, alTerminar: alCerrar },
  );
  const error = asignar.error ?? responsables.error;
  const opciones = responsables.data ?? [];
  // El responsable actual puede haberse desactivado y ya no figurar entre los disponibles.
  const actual = incidencia.responsable;
  const faltaActual = actual && !opciones.some((r) => r.id === actual.id);

  return (
    <Modal titulo={`Asignar incidencia #${incidencia.numero}`} ancho={440} alCerrar={alCerrar}>
      <Formulario
        onSubmit={(evento) => {
          evento.preventDefault();
          asignar.mutate();
        }}
      >
        {error && <Mensaje>{mensajeDeError(error)}</Mensaje>}
        <Campo etiqueta="Responsable" ayuda="Solo técnicos y administradores activos.">
          <Selector value={elegido} disabled={responsables.isPending} onChange={(e) => setElegido(e.target.value)}>
            <option value="">Sin asignar</option>
            {faltaActual && <option value={actual.id}>{actual.nombre}</option>}
            {opciones.map((r) => (
              <option key={r.id} value={r.id}>
                {r.nombre}
              </option>
            ))}
          </Selector>
        </Campo>
        <AccionesFormulario>
          <Boton variante="fantasma" onClick={alCerrar}>
            Cancelar
          </Boton>
          <Boton type="submit" ocupado={asignar.isPending} disabled={responsables.isPending}>
            Guardar
          </Boton>
        </AccionesFormulario>
      </Formulario>
    </Modal>
  );
}
