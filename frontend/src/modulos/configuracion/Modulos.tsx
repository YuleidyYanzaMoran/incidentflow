'use client';

import { Pencil } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Boton, BotonIcono } from '@/componentes/ui/Boton';
import { AccionesFormulario, Campo, Casilla, Entrada, Formulario, LineaCasilla, Mensaje } from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Modal } from '@/componentes/ui/Modal';
import { Insignia } from '@/componentes/ui/Superficies';
import { Celda, Tabla } from '@/componentes/ui/Tabla';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { recargarPerfil } from '@/lib/sesion';
import { usePermiso } from '@/modulos/auth/permisos';
import { useModulos, type Modulo } from './datos';

const AMBITOS = { general: 'Todos los roles', administrativo: 'Roles administrativos', superadmin: 'Solo superadministrador' };

export function Modulos() {
  const modulos = useModulos();
  const puedeEditar = usePermiso('configuracion.modulos', 'actualizacion');
  const [editado, setEditado] = useState<Modulo | null>(null);
  return (
    <>
      <Resultado consulta={modulos}>
        {(lista) => (
          <Tabla columnas={['Módulo', 'Código', 'Se asigna a', 'Posición', 'Estado', '']}>
            {lista.map((m) => (
              <tr key={m.id}>
                <Celda columna="Módulo">{m.nombre}</Celda>
                <Celda columna="Código">
                  <code>{m.codigo}</code>
                </Celda>
                <Celda columna="Se asigna a">{AMBITOS[m.ambito]}</Celda>
                <Celda columna="Posición">{m.posicion}</Celda>
                <Celda columna="Estado">
                  <Insignia $tono={m.activo ? 'exito' : 'neutro'}>{m.activo ? 'Activo' : 'Inactivo'}</Insignia>
                </Celda>
                <Celda columna="">
                  {puedeEditar && (
                    <BotonIcono etiqueta={`Editar ${m.nombre}`} onClick={() => setEditado(m)}>
                      <Pencil size={17} />
                    </BotonIcono>
                  )}
                </Celda>
              </tr>
            ))}
          </Tabla>
        )}
      </Resultado>
      {editado && <EditarModulo modulo={editado} alCerrar={() => setEditado(null)} />}
    </>
  );
}

interface Datos {
  nombre: string;
  posicion: number;
  activo: boolean;
}

function EditarModulo({ modulo, alCerrar }: { modulo: Modulo; alCerrar: () => void }) {
  const fijo = modulo.ambito === 'superadmin';
  const { register, handleSubmit, formState } = useForm<Datos>({
    defaultValues: { nombre: modulo.nombre, posicion: modulo.posicion, activo: modulo.activo },
  });
  const guardar = useAccion(
    (datos: Datos) => api(`/configuracion/modulos/${modulo.id}`, { metodo: 'PUT', cuerpo: datos }),
    {
      invalidar: ['modulos'],
      errorEnFormulario: true,
      exito: 'Módulo actualizado.',
      alTerminar: () => {
        alCerrar();
        // El menú usa el nombre, la posición y el estado de los módulos.
        void recargarPerfil();
      },
    },
  );
  const { errors } = formState;
  return (
    <Modal titulo="Editar módulo" ancho={440} alCerrar={alCerrar}>
      <Formulario onSubmit={handleSubmit((datos) => guardar.mutate(datos))} noValidate>
        {guardar.error && <Mensaje>{mensajeDeError(guardar.error)}</Mensaje>}
        <Campo etiqueta="Nombre" error={errors.nombre?.message}>
          <Entrada
            autoFocus
            maxLength={100}
            aria-invalid={!!errors.nombre}
            {...register('nombre', { validate: (v) => v.trim() !== '' || 'Escriba el nombre.' })}
          />
        </Campo>
        <Campo etiqueta="Posición en el menú" error={errors.posicion?.message}>
          <Entrada
            type="number"
            min={0}
            aria-invalid={!!errors.posicion}
            {...register('posicion', {
              valueAsNumber: true,
              validate: (v) => (Number.isInteger(v) && v >= 0) || 'Use un número entero, desde 0.',
            })}
          />
        </Campo>
        {fijo ? (
          <Mensaje tipo="info">Los módulos de configuración no se pueden desactivar.</Mensaje>
        ) : (
          <LineaCasilla>
            <Casilla {...register('activo')} /> Activo: si lo desactiva, nadie podrá usarlo
          </LineaCasilla>
        )}
        <AccionesFormulario>
          <Boton variante="fantasma" onClick={alCerrar}>
            Cancelar
          </Boton>
          <Boton type="submit" ocupado={guardar.isPending}>
            Guardar cambios
          </Boton>
        </AccionesFormulario>
      </Formulario>
    </Modal>
  );
}
