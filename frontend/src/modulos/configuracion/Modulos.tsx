'use client';

import { Pencil } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import styled from 'styled-components';
import { iconoDe, ICONOS, PANTALLAS } from '@/componentes/disposicion/navegacion';
import { Boton, BotonIcono } from '@/componentes/ui/Boton';
import { AccionesFormulario, Campo, Casilla, Entrada, Formulario, LineaCasilla, Mensaje } from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Modal } from '@/componentes/ui/Modal';
import { Insignia } from '@/componentes/ui/Superficies';
import { Celda, Tabla } from '@/componentes/ui/Tabla';
import { suave, tema } from '@/estilos/tema';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { recargarPerfil } from '@/lib/sesion';
import { usePermiso } from '@/modulos/auth/permisos';
import { useModulos, type Modulo } from './datos';

const AMBITOS = { general: 'Todos los roles', administrativo: 'Roles administrativos', superadmin: 'Solo superadministrador' };

const Nombre = styled.span`
  display: inline-flex;
  align-items: center;
  gap: 10px;
`;

const Iconos = styled.fieldset`
  padding: 0;
  border: 0;
  legend {
    margin-bottom: 6px;
    font-size: 13px;
    font-weight: 500;
  }
  > div {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
  }
  label {
    position: relative;
    display: grid;
    place-items: center;
    width: 40px;
    height: 40px;
    border: 1px solid ${tema.color.borde};
    border-radius: ${tema.radio.medio};
    color: ${tema.color.textoSuave};
    cursor: pointer;
  }
  label:has(:checked) {
    border-color: ${tema.color.primario};
    background: ${suave(tema.color.primario)};
    color: ${tema.color.primario};
  }
  label:has(:focus-visible) {
    outline: 2px solid ${tema.color.primario};
    outline-offset: 2px;
  }
  input {
    position: absolute;
    inset: 0;
    margin: 0;
    opacity: 0;
    cursor: pointer;
  }
`;

/** "Solo permisos": el módulo no tiene pantalla, así que no puede aparecer en el menú. */
const enMenu = (m: Modulo) => (!PANTALLAS[m.codigo] ? 'Solo permisos' : m.visible_en_menu ? 'Sí' : 'No');

export function Modulos() {
  const modulos = useModulos();
  const puedeEditar = usePermiso('configuracion.modulos', 'actualizacion');
  const [editado, setEditado] = useState<Modulo | null>(null);
  return (
    <>
      <Resultado consulta={modulos}>
        {(lista) => (
          <Tabla columnas={['Módulo', 'Código', 'Se asigna a', 'En el menú', 'Posición', 'Estado', '']}>
            {lista.map((m) => {
              const Icono = iconoDe(m.icono);
              return (
                <tr key={m.id}>
                  <Celda columna="Módulo">
                    <Nombre>
                      <Icono size={17} aria-hidden /> {m.nombre}
                    </Nombre>
                  </Celda>
                  <Celda columna="Código">
                    <code>{m.codigo}</code>
                  </Celda>
                  <Celda columna="Se asigna a">{AMBITOS[m.ambito]}</Celda>
                  <Celda columna="En el menú">{enMenu(m)}</Celda>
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
              );
            })}
          </Tabla>
        )}
      </Resultado>
      {editado && <EditarModulo modulo={editado} alCerrar={() => setEditado(null)} />}
    </>
  );
}

interface Datos {
  nombre: string;
  icono: string;
  posicion: number;
  visible_en_menu: boolean;
  activo: boolean;
}

function EditarModulo({ modulo, alCerrar }: { modulo: Modulo; alCerrar: () => void }) {
  const fijo = modulo.ambito === 'superadmin';
  const tienePantalla = modulo.codigo in PANTALLAS;
  const { register, handleSubmit, formState } = useForm<Datos>({
    defaultValues: {
      nombre: modulo.nombre,
      icono: modulo.icono,
      posicion: modulo.posicion,
      visible_en_menu: modulo.visible_en_menu,
      activo: modulo.activo,
    },
  });
  const guardar = useAccion(
    (datos: Datos) => api(`/configuracion/modulos/${modulo.id}`, { metodo: 'PUT', cuerpo: datos }),
    {
      invalidar: ['modulos'],
      errorEnFormulario: true,
      exito: 'Módulo actualizado.',
      alTerminar: () => {
        alCerrar();
        // El menú se arma con estos datos.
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
        <Iconos>
          <legend>Icono</legend>
          <div>
            {Object.entries(ICONOS).map(([codigo, { texto, Icono }]) => (
              <label key={codigo} title={texto}>
                <input type="radio" value={codigo} aria-label={texto} {...register('icono')} />
                <Icono size={18} aria-hidden />
              </label>
            ))}
          </div>
        </Iconos>
        <Campo etiqueta="Posición" ayuda="Las opciones se ordenan de menor a mayor." error={errors.posicion?.message}>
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
          <Mensaje tipo="info">Los módulos de configuración no se pueden desactivar ni ocultar.</Mensaje>
        ) : (
          <>
            {tienePantalla && (
              <LineaCasilla>
                <Casilla {...register('visible_en_menu')} /> Mostrar en el menú (ocultarlo no quita el acceso)
              </LineaCasilla>
            )}
            <LineaCasilla>
              <Casilla {...register('activo')} /> Activo: si lo desactiva, nadie podrá usarlo
            </LineaCasilla>
          </>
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
