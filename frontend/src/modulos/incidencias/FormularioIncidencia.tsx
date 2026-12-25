'use client';

import { useForm } from 'react-hook-form';
import { Boton } from '@/componentes/ui/Boton';
import { AccionesFormulario, AreaTexto, Campo, Entrada, Formulario, Mensaje, Selector } from '@/componentes/ui/Campos';
import { Modal } from '@/componentes/ui/Modal';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { PRIORIDADES, type Incidencia, type Prioridad } from './datos';

interface Datos {
  titulo: string;
  descripcion: string;
  prioridad: Prioridad;
}

interface Props {
  /** Si no se indica, el formulario registra una incidencia nueva. */
  incidencia?: Incidencia;
  alCerrar: () => void;
  alGuardar?: (incidencia: Incidencia) => void;
}

export function FormularioIncidencia({ incidencia, alCerrar, alGuardar }: Props) {
  const { register, handleSubmit, formState } = useForm<Datos>({
    defaultValues: {
      titulo: incidencia?.titulo ?? '',
      descripcion: incidencia?.descripcion ?? '',
      prioridad: incidencia?.prioridad ?? 'media',
    },
  });
  const guardar = useAccion(
    (datos: Datos) =>
      incidencia
        ? api<Incidencia>(`/incidencias/${incidencia.id}`, { metodo: 'PUT', cuerpo: datos })
        : api<Incidencia>('/incidencias', { metodo: 'POST', cuerpo: datos }),
    {
      invalidar: ['incidencias'],
      errorEnFormulario: true,
      exito: incidencia ? 'Incidencia actualizada.' : 'Incidencia registrada.',
      alTerminar: (resultado) => {
        alCerrar();
        alGuardar?.(resultado);
      },
    },
  );

  return (
    <Modal titulo={incidencia ? `Editar incidencia #${incidencia.numero}` : 'Nueva incidencia'} ancho={600} alCerrar={alCerrar}>
      <Formulario onSubmit={handleSubmit((datos) => guardar.mutate(datos))} noValidate>
        {guardar.error && <Mensaje>{mensajeDeError(guardar.error)}</Mensaje>}
        <Campo etiqueta="Título" error={formState.errors.titulo?.message}>
          <Entrada
            autoFocus
            maxLength={200}
            aria-invalid={!!formState.errors.titulo}
            {...register('titulo', { validate: (v) => v.trim() !== '' || 'El título es obligatorio.' })}
          />
        </Campo>
        <Campo etiqueta="Descripción" ayuda="Qué ocurre, desde cuándo y a quién afecta.">
          <AreaTexto maxLength={5000} {...register('descripcion')} />
        </Campo>
        <Campo etiqueta="Prioridad">
          <Selector {...register('prioridad')}>
            {Object.entries(PRIORIDADES).map(([valor, { texto }]) => (
              <option key={valor} value={valor}>
                {texto}
              </option>
            ))}
          </Selector>
        </Campo>
        <AccionesFormulario>
          <Boton variante="fantasma" onClick={alCerrar}>
            Cancelar
          </Boton>
          <Boton type="submit" ocupado={guardar.isPending}>
            {incidencia ? 'Guardar cambios' : 'Registrar'}
          </Boton>
        </AccionesFormulario>
      </Formulario>
    </Modal>
  );
}
