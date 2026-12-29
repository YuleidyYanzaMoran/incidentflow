'use client';

import { Eye, EyeOff } from 'lucide-react';
import { useState, type ComponentProps, type ReactNode } from 'react';
import styled, { css } from 'styled-components';
import { suave, tema } from '@/estilos/tema';
import { BotonIcono } from './Boton';

const estiloEntrada = css`
  width: 100%;
  min-height: 40px;
  padding: 8px 12px;
  background: ${tema.color.fondo};
  border: 1px solid ${tema.color.bordeFuerte};
  border-radius: ${tema.radio.medio};
  &::placeholder {
    color: ${tema.color.textoSuave};
  }
  &[aria-invalid='true'] {
    border-color: ${tema.color.peligro};
  }
  &:disabled {
    opacity: 0.6;
  }
`;

export const Entrada = styled.input`
  ${estiloEntrada}
`;

export const Selector = styled.select`
  ${estiloEntrada}
`;

export const AreaTexto = styled.textarea`
  ${estiloEntrada}
  min-height: 130px;
  resize: vertical;
`;

const Contenedor = styled.div`
  display: grid;
  gap: 4px;
  min-width: 0;
  label {
    display: grid;
    gap: 6px;
  }
`;

const Etiqueta = styled.span`
  font-size: 13px;
  font-weight: 500;
`;

const Nota = styled.span<{ $error?: boolean }>`
  font-size: 12px;
  color: ${(p) => (p.$error ? tema.color.peligro : tema.color.textoSuave)};
`;

interface PropsCampo {
  etiqueta: string;
  error?: string;
  ayuda?: string;
  children: ReactNode;
}

export function Campo({ etiqueta, error, ayuda, children }: PropsCampo) {
  return (
    <Contenedor>
      <label>
        <Etiqueta>{etiqueta}</Etiqueta>
        {children}
      </label>
      {error ? (
        <Nota $error role="alert">
          {error}
        </Nota>
      ) : (
        ayuda && <Nota>{ayuda}</Nota>
      )}
    </Contenedor>
  );
}

const ConBoton = styled.span`
  position: relative;
  display: block;
  input {
    padding-right: 46px;
  }
  button {
    position: absolute;
    right: 4px;
    top: 3px;
  }
`;

export function EntradaClave(props: ComponentProps<typeof Entrada>) {
  const [visible, setVisible] = useState(false);
  return (
    <ConBoton>
      <Entrada {...props} type={visible ? 'text' : 'password'} />
      <BotonIcono etiqueta={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'} onClick={() => setVisible(!visible)}>
        {visible ? <EyeOff size={17} /> : <Eye size={17} />}
      </BotonIcono>
    </ConBoton>
  );
}

export const Casilla = styled.input.attrs({ type: 'checkbox' })`
  width: 18px;
  height: 18px;
  accent-color: ${tema.color.primario};
  cursor: pointer;
  &:disabled {
    cursor: not-allowed;
  }
`;

export const LineaCasilla = styled.label`
  display: flex;
  align-items: center;
  gap: 10px;
  cursor: pointer;
`;

export const Formulario = styled.form`
  display: grid;
  gap: 16px;
`;

export const AccionesFormulario = styled.div`
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 4px;
`;

const colorAviso = { error: tema.color.peligro, info: tema.color.primario, aviso: tema.color.aviso };

const EstiloMensaje = styled.p<{ $tipo: keyof typeof colorAviso }>`
  padding: 10px 14px;
  border: 1px solid ${(p) => suave(colorAviso[p.$tipo], 35)};
  border-radius: ${tema.radio.medio};
  background: ${(p) => suave(colorAviso[p.$tipo], 10)};
  overflow-wrap: anywhere;
`;

export function Mensaje({ tipo = 'error', children }: { tipo?: keyof typeof colorAviso; children: ReactNode }) {
  return (
    <EstiloMensaje $tipo={tipo} role={tipo === 'error' ? 'alert' : 'status'}>
      {children}
    </EstiloMensaje>
  );
}

/** Reglas de la contraseña, las mismas que valida el backend. */
export const REGLAS_CLAVE = {
  required: 'Escriba la contraseña nueva.',
  minLength: { value: 8, message: 'Use al menos 8 caracteres.' },
  maxLength: { value: 128, message: 'Use 128 caracteres como máximo.' },
  validate: (clave: string) =>
    (/\p{Lu}/u.test(clave) && /\p{Ll}/u.test(clave) && /\p{Nd}/u.test(clave)) || 'Combine mayúsculas, minúsculas y números.',
};

export const REGLAS_CORREO = {
  required: 'Escriba su correo.',
  pattern: { value: /^\s*[^\s@]+@[^\s@]+\s*$/, message: 'El correo no tiene un formato válido.' },
};
