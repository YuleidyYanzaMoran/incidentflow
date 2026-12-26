'use client';

import { useForm } from 'react-hook-form';
import { Boton } from '@/componentes/ui/Boton';
import { AccionesFormulario, Campo, Entrada, Formulario, Mensaje, REGLAS_CORREO, Selector } from '@/componentes/ui/Campos';
import { Modal } from '@/componentes/ui/Modal';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { recargarPerfil, useSesion } from '@/lib/sesion';
import type { RolAsignable, Usuario } from './datos';

interface Datos {
  nombre: string;
  correo: string;
  rol_id: string;
}

interface Props {
  /** Si no se indica, el formulario crea un usuario nuevo. */
  usuario?: Usuario;
  roles: RolAsignable[];
  alCerrar: () => void;
}

export function FormularioUsuario({ usuario, roles, alCerrar }: Props) {
  const esUnoMismo = useSesion((s) => s.perfil?.id) === usuario?.id;
  const { register, handleSubmit, formState } = useForm<Datos>({
    defaultValues: { nombre: usuario?.nombre ?? '', correo: usuario?.correo ?? '', rol_id: usuario?.rol_id ?? '' },
  });
  const guardar = useAccion(
    (datos: Datos) => {
      // Un campo deshabilitado no se envía, pero la API siempre espera el rol.
      const cuerpo = { ...datos, correo: datos.correo.trim(), rol_id: datos.rol_id || usuario?.rol_id };
      return usuario
        ? api(`/usuarios/${usuario.id}`, { metodo: 'PUT', cuerpo })
        : api('/usuarios', { metodo: 'POST', cuerpo });
    },
    {
      invalidar: ['usuarios', 'responsables', 'incidencias'],
      errorEnFormulario: true,
      exito: usuario ? 'Usuario actualizado.' : 'Usuario creado. Recibirá su contraseña temporal por correo.',
      alTerminar: () => {
        alCerrar();
        if (esUnoMismo) void recargarPerfil();
      },
    },
  );
  const { errors } = formState;

  return (
    <Modal titulo={usuario ? 'Editar usuario' : 'Nuevo usuario'} alCerrar={alCerrar}>
      <Formulario onSubmit={handleSubmit((datos) => guardar.mutate(datos))} noValidate>
        {guardar.error && <Mensaje>{mensajeDeError(guardar.error)}</Mensaje>}
        <Campo etiqueta="Nombre completo" error={errors.nombre?.message}>
          <Entrada
            autoFocus
            maxLength={150}
            aria-invalid={!!errors.nombre}
            {...register('nombre', { validate: (v) => v.trim() !== '' || 'Escriba el nombre.' })}
          />
        </Campo>
        <Campo etiqueta="Correo" error={errors.correo?.message}>
          <Entrada type="email" maxLength={254} aria-invalid={!!errors.correo} {...register('correo', REGLAS_CORREO)} />
        </Campo>
        <Campo
          etiqueta="Rol"
          error={errors.rol_id?.message}
          ayuda={
            esUnoMismo
              ? 'No puede cambiar su propio rol.'
              : usuario && 'Al cambiar el rol se cierran sus sesiones y se quitan sus restricciones de permisos.'
          }
        >
          <Selector
            aria-invalid={!!errors.rol_id}
            {...register('rol_id', { required: esUnoMismo ? false : 'Elija un rol.', disabled: esUnoMismo })}
          >
            <option value="">Elija un rol</option>
            {roles.map((r) => (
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
          <Boton type="submit" ocupado={guardar.isPending}>
            {usuario ? 'Guardar cambios' : 'Crear usuario'}
          </Boton>
        </AccionesFormulario>
      </Formulario>
    </Modal>
  );
}
