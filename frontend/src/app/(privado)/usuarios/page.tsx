'use client';

import { KeyRound, Pencil, Plus, Power, Search, ShieldCheck, Trash2 } from 'lucide-react';
import { useState } from 'react';
import styled from 'styled-components';
import { Boton, BotonIcono } from '@/componentes/ui/Boton';
import { Campo, Entrada, Selector } from '@/componentes/ui/Campos';
import { EstadoVacio, Resultado } from '@/componentes/ui/Estados';
import { Confirmacion } from '@/componentes/ui/Modal';
import { EncabezadoPagina, Filtros, Insignia } from '@/componentes/ui/Superficies';
import { Celda, Paginacion, Tabla } from '@/componentes/ui/Tabla';
import { api } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { formatearFecha } from '@/lib/formato';
import { useSesion } from '@/lib/sesion';
import { RequiereModulo, usePermiso } from '@/modulos/auth/permisos';
import { useRolesAsignables, useUsuarios, type FiltroUsuarios, type Usuario } from '@/modulos/usuarios/datos';
import { FormularioUsuario } from '@/modulos/usuarios/FormularioUsuario';
import { PermisosUsuario } from '@/modulos/usuarios/PermisosUsuario';

const Busqueda = styled.form`
  display: flex;
  align-items: end;
  gap: 8px;
  > div {
    flex: 1;
  }
`;

const Botones = styled.div`
  display: flex;
  justify-content: flex-end;
`;

type Ventana =
  | { tipo: 'crear' }
  | { tipo: 'editar' | 'permisos' | 'activar' | 'restablecer' | 'eliminar'; usuario: Usuario };

export default function PaginaUsuarios() {
  return (
    <RequiereModulo modulo="usuarios">
      <Listado />
    </RequiereModulo>
  );
}

function Listado() {
  const propioId = useSesion((s) => s.perfil?.id);
  const puedeCrear = usePermiso('usuarios', 'escritura');
  const puedeEditar = usePermiso('usuarios', 'actualizacion');
  const puedeEliminar = usePermiso('usuarios', 'eliminacion');
  const [filtro, setFiltro] = useState<FiltroUsuarios>({ texto: '', rol_id: '', activo: '', pagina: 1 });
  const [ventana, setVentana] = useState<Ventana | null>(null);

  const usuarios = useUsuarios(filtro);
  const roles = useRolesAsignables();
  const listaRoles = roles.data ?? [];
  const superadmin = listaRoles.find((r) => r.codigo === 'superadmin')?.id;
  const filtrar = (cambio: Partial<FiltroUsuarios>) => setFiltro({ ...filtro, pagina: 1, ...cambio });
  const cerrar = () => setVentana(null);

  return (
    <>
      <EncabezadoPagina titulo="Usuarios">
        {puedeCrear && (
          <Boton onClick={() => setVentana({ tipo: 'crear' })}>
            <Plus size={17} aria-hidden /> Nuevo usuario
          </Boton>
        )}
      </EncabezadoPagina>

      <Filtros>
        <Busqueda
          role="search"
          onSubmit={(evento) => {
            evento.preventDefault();
            filtrar({ texto: String(new FormData(evento.currentTarget).get('texto')).trim() });
          }}
        >
          <Campo etiqueta="Buscar">
            <Entrada type="search" name="texto" placeholder="Nombre o correo" />
          </Campo>
          <Boton type="submit" variante="secundario" aria-label="Buscar">
            <Search size={17} aria-hidden />
          </Boton>
        </Busqueda>
        <Campo etiqueta="Rol">
          <Selector value={filtro.rol_id} onChange={(e) => filtrar({ rol_id: e.target.value })}>
            <option value="">Todos</option>
            {listaRoles.map((r) => (
              <option key={r.id} value={r.id}>
                {r.nombre}
              </option>
            ))}
          </Selector>
        </Campo>
        <Campo etiqueta="Estado">
          <Selector value={filtro.activo} onChange={(e) => filtrar({ activo: e.target.value })}>
            <option value="">Todos</option>
            <option value="true">Activos</option>
            <option value="false">Inactivos</option>
          </Selector>
        </Campo>
      </Filtros>

      <Resultado consulta={usuarios}>
        {(pagina) =>
          pagina.elementos.length === 0 ? (
            <EstadoVacio titulo="No hay usuarios para mostrar" detalle="Pruebe con otros filtros." />
          ) : (
            <>
              <Tabla columnas={['Nombre', 'Correo', 'Rol', 'Estado', 'Creado', '']}>
                {pagina.elementos.map((u) => {
                  const esOtro = u.id !== propioId;
                  return (
                    <tr key={u.id}>
                      <Celda columna="Nombre">{u.nombre}</Celda>
                      <Celda columna="Correo">{u.correo}</Celda>
                      <Celda columna="Rol">{u.rol}</Celda>
                      <Celda columna="Estado">
                        {!u.activo ? (
                          <Insignia>Inactivo</Insignia>
                        ) : u.debe_cambiar_clave ? (
                          <Insignia $tono="aviso">Clave temporal</Insignia>
                        ) : (
                          <Insignia $tono="exito">Activo</Insignia>
                        )}
                      </Celda>
                      <Celda columna="Creado">{formatearFecha(u.fecha_creacion)}</Celda>
                      <Celda columna="">
                        <Botones>
                          {puedeEditar && (
                            <BotonIcono etiqueta={`Editar a ${u.nombre}`} onClick={() => setVentana({ tipo: 'editar', usuario: u })}>
                              <Pencil size={17} />
                            </BotonIcono>
                          )}
                          {puedeEditar && esOtro && (
                            <>
                              {u.rol_id !== superadmin && (
                                <BotonIcono
                                  etiqueta={`Permisos de ${u.nombre}`}
                                  onClick={() => setVentana({ tipo: 'permisos', usuario: u })}
                                >
                                  <ShieldCheck size={17} />
                                </BotonIcono>
                              )}
                              <BotonIcono
                                etiqueta={`Restablecer la contraseña de ${u.nombre}`}
                                onClick={() => setVentana({ tipo: 'restablecer', usuario: u })}
                              >
                                <KeyRound size={17} />
                              </BotonIcono>
                              <BotonIcono
                                etiqueta={`${u.activo ? 'Desactivar' : 'Activar'} a ${u.nombre}`}
                                onClick={() => setVentana({ tipo: 'activar', usuario: u })}
                              >
                                <Power size={17} />
                              </BotonIcono>
                            </>
                          )}
                          {puedeEliminar && esOtro && (
                            <BotonIcono
                              peligro
                              etiqueta={`Eliminar a ${u.nombre}`}
                              onClick={() => setVentana({ tipo: 'eliminar', usuario: u })}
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
              <Paginacion pagina={pagina} alCambiar={(n) => filtrar({ pagina: n })} />
            </>
          )
        }
      </Resultado>

      {ventana?.tipo === 'crear' && <FormularioUsuario roles={listaRoles} alCerrar={cerrar} />}
      {ventana?.tipo === 'editar' && <FormularioUsuario usuario={ventana.usuario} roles={listaRoles} alCerrar={cerrar} />}
      {ventana?.tipo === 'permisos' && <PermisosUsuario usuario={ventana.usuario} alCerrar={cerrar} />}
      {ventana?.tipo === 'activar' && <ConfirmarActivo usuario={ventana.usuario} alCerrar={cerrar} />}
      {ventana?.tipo === 'restablecer' && <ConfirmarRestablecer usuario={ventana.usuario} alCerrar={cerrar} />}
      {ventana?.tipo === 'eliminar' && <ConfirmarEliminar usuario={ventana.usuario} alCerrar={cerrar} />}
    </>
  );
}

interface PropsVentana {
  usuario: Usuario;
  alCerrar: () => void;
}

const AFECTADAS = ['usuarios', 'responsables'];

function ConfirmarActivo({ usuario, alCerrar }: PropsVentana) {
  const accion = useAccion(
    () => api(`/usuarios/${usuario.id}/activo`, { metodo: 'PUT', cuerpo: { activo: !usuario.activo } }),
    {
      invalidar: AFECTADAS,
      errorEnFormulario: true,
      exito: usuario.activo ? 'Usuario desactivado.' : 'Usuario activado.',
      alTerminar: alCerrar,
    },
  );
  return (
    <Confirmacion
      titulo={usuario.activo ? 'Desactivar usuario' : 'Activar usuario'}
      textoAccion={usuario.activo ? 'Desactivar' : 'Activar'}
      peligro={usuario.activo}
      accion={accion}
      alCerrar={alCerrar}
    >
      {usuario.activo
        ? `${usuario.nombre} no podrá entrar y se cerrarán sus sesiones.`
        : `${usuario.nombre} podrá volver a entrar con su contraseña.`}
    </Confirmacion>
  );
}

function ConfirmarRestablecer({ usuario, alCerrar }: PropsVentana) {
  const accion = useAccion(() => api(`/usuarios/${usuario.id}/restablecer-clave`, { metodo: 'POST' }), {
    invalidar: ['usuarios'],
    errorEnFormulario: true,
    exito: 'Contraseña restablecida. La temporal se envía por correo.',
    alTerminar: alCerrar,
  });
  return (
    <Confirmacion titulo="Restablecer contraseña" textoAccion="Restablecer" accion={accion} alCerrar={alCerrar}>
      Se enviará una contraseña temporal a {usuario.correo}. La actual dejará de servir y se cerrarán sus sesiones.
    </Confirmacion>
  );
}

function ConfirmarEliminar({ usuario, alCerrar }: PropsVentana) {
  const accion = useAccion(() => api(`/usuarios/${usuario.id}`, { metodo: 'DELETE' }), {
    invalidar: AFECTADAS,
    errorEnFormulario: true,
    exito: 'Usuario eliminado.',
    alTerminar: alCerrar,
  });
  return (
    <Confirmacion titulo="Eliminar usuario" textoAccion="Eliminar" peligro accion={accion} alCerrar={alCerrar}>
      {usuario.nombre} no podrá volver a entrar. Sus incidencias y su historial se conservan.
    </Confirmacion>
  );
}
