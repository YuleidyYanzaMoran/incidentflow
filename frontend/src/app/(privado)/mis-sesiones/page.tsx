'use client';

import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Boton } from '@/componentes/ui/Boton';
import { Resultado } from '@/componentes/ui/Estados';
import { Confirmacion } from '@/componentes/ui/Modal';
import { EncabezadoPagina, Insignia } from '@/componentes/ui/Superficies';
import { Celda, Tabla } from '@/componentes/ui/Tabla';
import { api } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { formatearFecha } from '@/lib/formato';
import type { SesionAbierta } from '@/modulos/auth/tipos';

export default function PaginaMisSesiones() {
  const [porCerrar, setPorCerrar] = useState<SesionAbierta | null>(null);
  const sesiones = useQuery({
    queryKey: ['sesiones'],
    queryFn: ({ signal }) => api<SesionAbierta[]>('/auth/sesiones', { senal: signal }),
  });
  return (
    <>
      <EncabezadoPagina titulo="Mis sesiones" detalle="Dispositivos en los que su cuenta está abierta." />
      <Resultado consulta={sesiones}>
        {(lista) => (
          <Tabla columnas={['Dispositivo', 'Dirección IP', 'Inicio', 'Último uso', '']}>
            {lista.map((s) => (
              <tr key={s.id}>
                <Celda columna="Dispositivo">{s.dispositivo ?? 'Desconocido'}</Celda>
                <Celda columna="Dirección IP">{s.ip ?? '—'}</Celda>
                <Celda columna="Inicio">{formatearFecha(s.inicio)}</Celda>
                <Celda columna="Último uso">{formatearFecha(s.ultimo_uso)}</Celda>
                <Celda columna="">
                  {s.es_actual ? (
                    <Insignia $tono="exito">Esta sesión</Insignia>
                  ) : (
                    <Boton variante="secundario" onClick={() => setPorCerrar(s)}>
                      Cerrar
                    </Boton>
                  )}
                </Celda>
              </tr>
            ))}
          </Tabla>
        )}
      </Resultado>
      {porCerrar && <CerrarSesionRemota sesion={porCerrar} alCerrar={() => setPorCerrar(null)} />}
    </>
  );
}

function CerrarSesionRemota({ sesion, alCerrar }: { sesion: SesionAbierta; alCerrar: () => void }) {
  const accion = useAccion(() => api(`/auth/sesiones/${sesion.id}`, { metodo: 'DELETE' }), {
    invalidar: ['sesiones'],
    errorEnFormulario: true,
    exito: 'Sesión cerrada.',
    alTerminar: alCerrar,
  });
  return (
    <Confirmacion titulo="Cerrar sesión remota" textoAccion="Cerrar sesión" peligro accion={accion} alCerrar={alCerrar}>
      Se cerrará la sesión de {sesion.dispositivo ?? 'un dispositivo desconocido'}. Si no la reconoce, cambie también su
      contraseña.
    </Confirmacion>
  );
}
