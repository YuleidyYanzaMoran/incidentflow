'use client';

import { X } from 'lucide-react';
import { useEffect, useId, useRef, type ReactNode } from 'react';
import styled from 'styled-components';
import { tema } from '@/estilos/tema';
import { mensajeDeError } from '@/lib/api';
import { Boton, BotonIcono } from './Boton';
import { AccionesFormulario, Mensaje } from './Campos';

const Dialogo = styled.dialog<{ $ancho: number }>`
  width: min(${(p) => p.$ancho}px, calc(100vw - 32px));
  max-height: calc(100dvh - 32px);
  margin: auto;
  padding: 24px;
  overflow-y: auto;
  background: ${tema.color.superficie};
  color: ${tema.color.texto};
  border: 1px solid ${tema.color.borde};
  border-radius: ${tema.radio.tarjeta};
  box-shadow: ${tema.sombra};
  &::backdrop {
    background: ${tema.color.velo};
  }
`;

const Titulo = styled.header`
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 16px;
  h2 {
    font-size: 18px;
    overflow-wrap: anywhere;
  }
`;

interface Props {
  titulo: string;
  ancho?: number;
  alCerrar: () => void;
  children: ReactNode;
}

/** Ventana modal nativa: retiene el foco y se cierra con Escape. Está abierta mientras esté montada. */
export function Modal({ titulo, ancho = 520, alCerrar, children }: Props) {
  const dialogo = useRef<HTMLDialogElement>(null);
  const idTitulo = useId();

  useEffect(() => {
    const elemento = dialogo.current;
    elemento?.showModal();
    return () => elemento?.close();
  }, []);

  return (
    <Dialogo
      ref={dialogo}
      $ancho={ancho}
      aria-labelledby={idTitulo}
      onCancel={(evento) => {
        evento.preventDefault();
        alCerrar();
      }}
    >
      <Titulo>
        <h2 id={idTitulo}>{titulo}</h2>
        <BotonIcono etiqueta="Cerrar" onClick={alCerrar}>
          <X size={18} />
        </BotonIcono>
      </Titulo>
      {children}
    </Dialogo>
  );
}

interface PropsConfirmacion {
  titulo: string;
  textoAccion: string;
  peligro?: boolean;
  accion: { isPending: boolean; error: unknown; mutate: () => void };
  alCerrar: () => void;
  children: ReactNode;
}

export function Confirmacion({ titulo, textoAccion, peligro, accion, alCerrar, children }: PropsConfirmacion) {
  return (
    <Modal titulo={titulo} ancho={440} alCerrar={alCerrar}>
      <div style={{ display: 'grid', gap: 16 }}>
        <p>{children}</p>
        {accion.error != null && <Mensaje>{mensajeDeError(accion.error)}</Mensaje>}
        <AccionesFormulario>
          <Boton variante="fantasma" onClick={alCerrar}>
            Cancelar
          </Boton>
          <Boton variante={peligro ? 'peligro' : 'primario'} ocupado={accion.isPending} onClick={() => accion.mutate()}>
            {textoAccion}
          </Boton>
        </AccionesFormulario>
      </div>
    </Modal>
  );
}
