'use client';

import { Pencil, Plus, ShieldCheck, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import styled from 'styled-components';
import { Boton, BotonIcono } from '@/componentes/ui/Boton';
import {
  AccionesFormulario,
  Campo,
  Casilla,
  Entrada,
  Formulario,
  LineaCasilla,
  Mensaje,
  Selector,
} from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Confirmacion, Modal } from '@/componentes/ui/Modal';
import { Insignia } from '@/componentes/ui/Superficies';
import { Celda, Tabla } from '@/componentes/ui/Tabla';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { usePermiso } from '@/modulos/auth/permisos';
import { useRoles, type Rol } from './datos';
import { PlantillaRol } from './PlantillaRol';

const Botones = styled.div`
  display: flex;
  justify-content: flex-end;
`;

const Barra = styled(Botones)`
  margin-bottom: 16px;
`;

type Ventana = { tipo: 'crear' } | { tipo: 'editar' | 'plantilla' | 'eliminar'; rol: Rol };

export function Roles() {
  const roles = useRoles();
  const puedeCrear = usePermiso('configuracion.roles', 'escritura');
  const puedeEditar = usePermiso('configuracion.roles', 'actualizacion');
  const puedeEliminar = usePermiso('configuracion.roles', 'eliminacion');
  // La plantilla se arma con la lista de módulos.
  const veModulos = usePermiso('configuracion.modulos');
  const [ventana, setVentana] = useState<Ventana | null>(null);
  const cerrar = () => setVentana(null);

  return (
    <>
      {puedeCrear && (
        <Barra>
          <Boton onClick={() => setVentana({ tipo: 'crear' })}>
            <Plus size={17} aria-hidden /> Nuevo rol
          </Boton>
        </Barra>
      )}
      <Resultado consulta={roles}>
        {(lista) => (
          <Tabla columnas={['Rol', 'Nivel', 'Tipo', 'Incidencias que ve', '']}>
            {lista.map((r) => {
              const editable = r.codigo !== 'superadmin';
              return (
                <tr key={r.id}>
                  <Celda columna="Rol">
                    {r.nombre} {r.es_sistema && <Insignia>Sistema</Insignia>}
                  </Celda>
                  <Celda columna="Nivel">{r.nivel}</Celda>
                  <Celda columna="Tipo">{r.es_administrativo ? 'Administrativo' : 'General'}</Celda>
                  <Celda columna="Incidencias que ve">{r.alcance_incidencias === 'todas' ? 'Todas' : 'Solo las propias'}</Celda>
                  <Celda columna="">
                    <Botones>
                      {veModulos && (
                        <BotonIcono etiqueta={`Permisos de ${r.nombre}`} onClick={() => setVentana({ tipo: 'plantilla', rol: r })}>
                          <ShieldCheck size={17} />
                        </BotonIcono>
                      )}
                      {puedeEditar && editable && (
                        <BotonIcono etiqueta={`Editar ${r.nombre}`} onClick={() => setVentana({ tipo: 'editar', rol: r })}>
                          <Pencil size={17} />
                        </BotonIcono>
                      )}
                      {puedeEliminar && !r.es_sistema && (
                        <BotonIcono
                          peligro
                          etiqueta={`Eliminar ${r.nombre}`}
                          onClick={() => setVentana({ tipo: 'eliminar', rol: r })}
                        >
                          <Trash2 size={17} />
                        </BotonIcono>
                      )}
                    </Botones>
                  </Celda>
                </tr>
              );
            })}
          </Tabla>
        )}
      </Resultado>
      {ventana?.tipo === 'crear' && <FormularioRol alCerrar={cerrar} />}
      {ventana?.tipo === 'editar' && <FormularioRol rol={ventana.rol} alCerrar={cerrar} />}
      {ventana?.tipo === 'plantilla' && <PlantillaRol rol={ventana.rol} alCerrar={cerrar} />}
      {ventana?.tipo === 'eliminar' && <EliminarRol rol={ventana.rol} alCerrar={cerrar} />}
    </>
  );
}

interface Datos {
  nombre: string;
  nivel: number;
  alcance_incidencias: Rol['alcance_incidencias'];
  es_administrativo: boolean;
}

function FormularioRol({ rol, alCerrar }: { rol?: Rol; alCerrar: () => void }) {
  const { register, handleSubmit, formState } = useForm<Datos>({
    defaultValues: {
      nombre: rol?.nombre ?? '',
      nivel: rol?.nivel ?? 50,
      alcance_incidencias: rol?.alcance_incidencias ?? 'propias',
      es_administrativo: rol?.es_administrativo ?? false,
    },
  });
  const guardar = useAccion(
    (datos: Datos) =>
      rol
        ? api(`/configuracion/roles/${rol.id}`, { metodo: 'PUT', cuerpo: datos })
        : api('/configuracion/roles', { metodo: 'POST', cuerpo: datos }),
    {
      invalidar: ['roles', 'usuarios'],
      errorEnFormulario: true,
      exito: rol ? 'Rol actualizado.' : 'Rol creado. Ahora asígnele permisos.',
      alTerminar: alCerrar,
    },
  );
  const { errors } = formState;
  return (
    <Modal titulo={rol ? 'Editar rol' : 'Nuevo rol'} ancho={460} alCerrar={alCerrar}>
      <Formulario onSubmit={handleSubmit((datos) => guardar.mutate(datos))} noValidate>
        {guardar.error && <Mensaje>{mensajeDeError(guardar.error)}</Mensaje>}
        <Campo etiqueta="Nombre" error={errors.nombre?.message}>
          <Entrada
            autoFocus
            maxLength={50}
            aria-invalid={!!errors.nombre}
            {...register('nombre', { validate: (v) => v.trim() !== '' || 'Escriba el nombre.' })}
          />
        </Campo>
        <Campo
          etiqueta="Nivel"
          error={errors.nivel?.message}
          ayuda={
            rol?.es_sistema
              ? 'El nivel de un rol del sistema no se puede cambiar.'
              : 'De 2 (más alto) a 99. Un rol administrativo gestiona solo a los de nivel inferior.'
          }
        >
          <Entrada
            type="number"
            min={2}
            max={99}
            readOnly={rol?.es_sistema}
            aria-invalid={!!errors.nivel}
            {...register('nivel', {
              valueAsNumber: true,
              validate: (v) => (Number.isInteger(v) && v >= 2 && v <= 99) || 'Use un número entre 2 y 99.',
            })}
          />
        </Campo>
        <Campo etiqueta="Incidencias que ve">
          <Selector {...register('alcance_incidencias')}>
            <option value="propias">Solo las propias</option>
            <option value="todas">Todas</option>
          </Selector>
        </Campo>
        {!rol && (
          <LineaCasilla>
            <Casilla {...register('es_administrativo')} /> Rol administrativo (no se puede cambiar después)
          </LineaCasilla>
        )}
        <AccionesFormulario>
          <Boton variante="fantasma" onClick={alCerrar}>
            Cancelar
          </Boton>
          <Boton type="submit" ocupado={guardar.isPending}>
            {rol ? 'Guardar cambios' : 'Crear rol'}
          </Boton>
        </AccionesFormulario>
      </Formulario>
    </Modal>
  );
}

function EliminarRol({ rol, alCerrar }: { rol: Rol; alCerrar: () => void }) {
  const accion = useAccion(() => api(`/configuracion/roles/${rol.id}`, { metodo: 'DELETE' }), {
    invalidar: ['roles', 'usuarios'],
    errorEnFormulario: true,
    exito: 'Rol eliminado.',
    alTerminar: alCerrar,
  });
  return (
    <Confirmacion titulo="Eliminar rol" textoAccion="Eliminar" peligro accion={accion} alCerrar={alCerrar}>
      Se eliminará el rol «{rol.nombre}». Solo es posible si no tiene usuarios asignados.
    </Confirmacion>
  );
}
