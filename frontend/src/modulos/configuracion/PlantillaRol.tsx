'use client';

import { useState } from 'react';
import { Boton } from '@/componentes/ui/Boton';
import { AccionesFormulario, Formulario, Mensaje } from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Modal } from '@/componentes/ui/Modal';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import type { Permiso } from '@/lib/tipos';
import { MatrizPermisos } from '@/modulos/auth/MatrizPermisos';
import { usePermiso } from '@/modulos/auth/permisos';
import { permisoMaximo, useModulos, usePlantilla, type Modulo, type Rol } from './datos';

interface Props {
  rol: Rol;
  alCerrar: () => void;
}

/** Permisos que reciben los usuarios de un rol. */
export function PlantillaRol({ rol, alCerrar }: Props) {
  const modulos = useModulos();
  const plantilla = usePlantilla(rol.id);
  return (
    <Modal titulo={`Permisos del rol ${rol.nombre}`} ancho={760} alCerrar={alCerrar}>
      <Resultado consulta={modulos}>
        {(lista) => (
          <Resultado consulta={plantilla}>
            {(permisos) => <Edicion rol={rol} modulos={lista} plantilla={permisos} alCerrar={alCerrar} />}
          </Resultado>
        )}
      </Resultado>
    </Modal>
  );
}

function Edicion({ rol, modulos, plantilla, alCerrar }: Props & { modulos: Modulo[]; plantilla: Permiso[] }) {
  const soloLectura = !usePermiso('configuracion.roles', 'actualizacion') || rol.codigo === 'superadmin';
  const [valor, setValor] = useState(plantilla);
  const guardar = useAccion(() => api(`/configuracion/roles/${rol.id}/plantilla`, { metodo: 'PUT', cuerpo: valor }), {
    exito: 'Permisos del rol actualizados.',
    errorEnFormulario: true,
    alTerminar: alCerrar,
  });
  const filas = modulos.flatMap((m) => {
    const maximo = permisoMaximo(rol, m);
    return maximo ? [{ modulo: m.codigo, nombre: m.activo ? m.nombre : `${m.nombre} (inactivo)`, maximo }] : [];
  });

  return (
    <Formulario
      onSubmit={(evento) => {
        evento.preventDefault();
        guardar.mutate();
      }}
    >
      {guardar.error && <Mensaje>{mensajeDeError(guardar.error)}</Mensaje>}
      {rol.codigo === 'superadmin' && <Mensaje tipo="info">El superadministrador siempre tiene todos los permisos.</Mensaje>}
      <MatrizPermisos filas={filas} valor={valor} soloLectura={soloLectura} alCambiar={setValor} />
      <AccionesFormulario>
        <Boton variante="fantasma" onClick={alCerrar}>
          {soloLectura ? 'Cerrar' : 'Cancelar'}
        </Boton>
        {!soloLectura && (
          <Boton type="submit" ocupado={guardar.isPending}>
            Guardar permisos
          </Boton>
        )}
      </AccionesFormulario>
    </Formulario>
  );
}
