'use client';

import { ArrowLeft, Pencil, Trash2, UserPlus } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { use, useState } from 'react';
import styled from 'styled-components';
import { Boton } from '@/componentes/ui/Boton';
import { Mensaje } from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Confirmacion } from '@/componentes/ui/Modal';
import { Acciones, EncabezadoPagina, Insignia, Tarjeta } from '@/componentes/ui/Superficies';
import { tema } from '@/estilos/tema';
import { api } from '@/lib/api';
import { clienteConsultas, useAccion } from '@/lib/consultas';
import { formatearFecha } from '@/lib/formato';
import { useSesion } from '@/lib/sesion';
import { RequiereModulo, usePermiso } from '@/modulos/auth/permisos';
import { ModalAsignar, ModalResolver, useCambiarEstado } from '@/modulos/incidencias/Acciones';
import { ESTADOS, PRIORIDADES, TRANSICIONES, useIncidencia, type Incidencia } from '@/modulos/incidencias/datos';
import { FormularioIncidencia } from '@/modulos/incidencias/FormularioIncidencia';
import { Historial } from '@/modulos/incidencias/Historial';

const Rejilla = styled.div`
  display: grid;
  grid-template-columns: minmax(0, 1fr) 320px;
  align-items: start;
  gap: 20px;
  @media (max-width: 1000px) {
    grid-template-columns: minmax(0, 1fr);
  }
`;

const Columna = styled.div`
  display: grid;
  gap: 20px;
  min-width: 0;
`;

const Descripcion = styled.p`
  white-space: pre-wrap;
  overflow-wrap: anywhere;
`;

const Datos = styled.dl`
  display: grid;
  gap: 14px;
  dt {
    margin-bottom: 2px;
    color: ${tema.color.textoSuave};
    font-size: 12px;
  }
`;

export default function PaginaIncidencia({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  return (
    <RequiereModulo modulo="incidencias">
      <Consulta id={id} />
    </RequiereModulo>
  );
}

function Consulta({ id }: { id: string }) {
  const incidencia = useIncidencia(id);
  return <Resultado consulta={incidencia}>{(datos) => <Detalle incidencia={datos} />}</Resultado>;
}

function Detalle({ incidencia: i }: { incidencia: Incidencia }) {
  const router = useRouter();
  const [ventana, setVentana] = useState<'editar' | 'asignar' | 'resolver' | 'eliminar' | null>(null);
  const cerrarVentana = () => setVentana(null);

  const esAdministrativo = useSesion((s) => s.perfil?.es_administrativo ?? false);
  const puedeEditar = usePermiso('incidencias', 'actualizacion');
  const puedeEliminar = usePermiso('incidencias', 'eliminacion') && esAdministrativo;
  const puedeAsignar = usePermiso('incidencias.asignacion', 'actualizacion');
  const puedeCambiarEstado = usePermiso('incidencias.estados', 'actualizacion');

  const cerrada = i.estado === 'cerrada';
  const cambiarEstado = useCambiarEstado(i);
  const eliminar = useAccion(() => api(`/incidencias/${i.id}`, { metodo: 'DELETE' }), {
    exito: 'Incidencia eliminada.',
    errorEnFormulario: true,
    alTerminar: () => {
      // Se marcan como vencidas sin pedirlas ya: el detalle respondería que la incidencia no existe.
      void clienteConsultas.invalidateQueries({ queryKey: ['incidencias'], refetchType: 'none' });
      router.replace('/incidencias');
    },
  });

  return (
    <>
      <Boton variante="fantasma" onClick={() => router.back()} style={{ marginBottom: 12, paddingLeft: 8 }}>
        <ArrowLeft size={17} aria-hidden /> Volver
      </Boton>
      <EncabezadoPagina titulo={i.titulo} detalle={`Incidencia #${i.numero}`}>
        <Acciones>
          {puedeCambiarEstado &&
            TRANSICIONES[i.estado].map((t) => (
              <Boton
                key={t.a}
                variante={t.principal ? 'primario' : 'secundario'}
                disabled={cambiarEstado.isPending}
                onClick={() => (t.a === 'resuelta' ? setVentana('resolver') : cambiarEstado.mutate({ estado: t.a }))}
              >
                {t.texto}
              </Boton>
            ))}
          {puedeAsignar && !cerrada && (
            <Boton variante="secundario" onClick={() => setVentana('asignar')}>
              <UserPlus size={16} aria-hidden /> Asignar
            </Boton>
          )}
          {puedeEditar && !cerrada && (
            <Boton variante="secundario" onClick={() => setVentana('editar')}>
              <Pencil size={16} aria-hidden /> Editar
            </Boton>
          )}
          {puedeEliminar && (
            <Boton variante="peligro" onClick={() => setVentana('eliminar')}>
              <Trash2 size={16} aria-hidden /> Eliminar
            </Boton>
          )}
        </Acciones>
      </EncabezadoPagina>

      <Rejilla>
        <Columna>
          {cerrada && <Mensaje tipo="aviso">Esta incidencia está cerrada. Para modificarla hay que reabrirla.</Mensaje>}
          <Tarjeta>
            <h2>Descripción</h2>
            <Descripcion>{i.descripcion || 'Sin descripción.'}</Descripcion>
          </Tarjeta>
          <Historial incidenciaId={i.id} />
        </Columna>
        <Tarjeta>
          <h2>Datos</h2>
          <Datos>
            <div>
              <dt>Estado</dt>
              <dd>
                <Insignia $tono={ESTADOS[i.estado].tono}>{ESTADOS[i.estado].texto}</Insignia>
              </dd>
            </div>
            <div>
              <dt>Prioridad</dt>
              <dd>
                <Insignia $tono={PRIORIDADES[i.prioridad].tono}>{PRIORIDADES[i.prioridad].texto}</Insignia>
              </dd>
            </div>
            <div>
              <dt>Responsable</dt>
              <dd>{i.responsable?.nombre ?? 'Sin asignar'}</dd>
            </div>
            <div>
              <dt>Registrada por</dt>
              <dd>{i.creador.nombre}</dd>
            </div>
            <div>
              <dt>Fecha de registro</dt>
              <dd>{formatearFecha(i.fecha_registro)}</dd>
            </div>
            <div>
              <dt>Última actualización</dt>
              <dd>{formatearFecha(i.fecha_actualizacion)}</dd>
            </div>
            <div>
              <dt>Fecha de resolución</dt>
              <dd>{formatearFecha(i.fecha_resolucion)}</dd>
            </div>
          </Datos>
        </Tarjeta>
      </Rejilla>

      {ventana === 'editar' && <FormularioIncidencia incidencia={i} alCerrar={cerrarVentana} />}
      {ventana === 'asignar' && <ModalAsignar incidencia={i} alCerrar={cerrarVentana} />}
      {ventana === 'resolver' && <ModalResolver incidencia={i} alCerrar={cerrarVentana} />}
      {ventana === 'eliminar' && (
        <Confirmacion titulo="Eliminar incidencia" textoAccion="Eliminar" peligro accion={eliminar} alCerrar={cerrarVentana}>
          La incidencia #{i.numero} dejará de aparecer en las listas y en el panel. Su historial se conserva.
        </Confirmacion>
      )}
    </>
  );
}
