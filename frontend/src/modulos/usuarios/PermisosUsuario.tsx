'use client';

import { useState } from 'react';
import { Boton } from '@/componentes/ui/Boton';
import { AccionesFormulario, Formulario, Mensaje } from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Modal } from '@/componentes/ui/Modal';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { MatrizPermisos } from '@/modulos/auth/MatrizPermisos';
import { usePermisosUsuario, type PermisoUsuario, type Usuario } from './datos';

interface Props {
  usuario: Usuario;
  alCerrar: () => void;
}

/** Quita permisos a un usuario. Nunca puede tener más que la plantilla de su rol. */
export function PermisosUsuario({ usuario, alCerrar }: Props) {
  const permisos = usePermisosUsuario(usuario.id);
  return (
    <Modal titulo={`Permisos de ${usuario.nombre}`} ancho={760} alCerrar={alCerrar}>
      <Resultado consulta={permisos}>
        {(datos) => <Edicion usuario={usuario} permisos={datos} alCerrar={alCerrar} />}
      </Resultado>
    </Modal>
  );
}

function Edicion({ usuario, permisos, alCerrar }: Props & { permisos: PermisoUsuario[] }) {
  const visibles = permisos.filter((p) => p.plantilla.lectura);
  const [valor, setValor] = useState(() => visibles.map((p) => p.efectivo));
  const guardar = useAccion(() => api(`/usuarios/${usuario.id}/permisos`, { metodo: 'PUT', cuerpo: valor }), {
    exito: 'Permisos actualizados.',
    errorEnFormulario: true,
    alTerminar: alCerrar,
  });

  return (
    <Formulario
      onSubmit={(evento) => {
        evento.preventDefault();
        guardar.mutate();
      }}
    >
      {guardar.error ? (
        <Mensaje>{mensajeDeError(guardar.error)}</Mensaje>
      ) : (
        <Mensaje tipo="info">
          Desmarque lo que este usuario no deba hacer. Solo aparecen los permisos de su rol ({usuario.rol}).
        </Mensaje>
      )}
      <MatrizPermisos
        filas={visibles.map((p) => ({ modulo: p.modulo, nombre: p.nombre, maximo: p.plantilla }))}
        valor={valor}
        alCambiar={setValor}
      />
      <AccionesFormulario>
        <Boton variante="secundario" onClick={() => setValor(visibles.map((p) => p.plantilla))}>
          Restaurar los del rol
        </Boton>
        <Boton variante="fantasma" onClick={alCerrar}>
          Cancelar
        </Boton>
        <Boton type="submit" ocupado={guardar.isPending}>
          Guardar permisos
        </Boton>
      </AccionesFormulario>
    </Formulario>
  );
}
