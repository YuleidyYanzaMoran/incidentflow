'use client';

import { useState } from 'react';
import styled from 'styled-components';
import { Boton } from '@/componentes/ui/Boton';
import { Campo, Entrada } from '@/componentes/ui/Campos';
import { Resultado } from '@/componentes/ui/Estados';
import { Tarjeta } from '@/componentes/ui/Superficies';
import { tema } from '@/estilos/tema';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { usePermiso } from '@/modulos/auth/permisos';
import { useParametros, type Parametro } from './datos';

const Lista = styled(Tarjeta)`
  display: grid;
  gap: 20px;
`;

const Fila = styled.form`
  display: flex;
  align-items: flex-end;
  gap: 12px;
  &:not(:last-child) {
    padding-bottom: 20px;
    border-bottom: 1px solid ${tema.color.borde};
  }
  > div {
    flex: 1;
  }
  > button {
    /* Alinea el botón con el campo, que lleva una línea de ayuda debajo. */
    margin-bottom: 22px;
  }
`;

export function Parametros() {
  const parametros = useParametros();
  return (
    <Resultado consulta={parametros}>
      {(lista) => (
        <Lista>
          {lista.map((p) => (
            <EditarParametro key={`${p.clave}=${p.valor}`} parametro={p} />
          ))}
        </Lista>
      )}
    </Resultado>
  );
}

function EditarParametro({ parametro: p }: { parametro: Parametro }) {
  const puedeEditar = usePermiso('configuracion.parametros', 'actualizacion');
  const [valor, setValor] = useState(p.valor);
  const guardar = useAccion(
    () => api(`/configuracion/parametros/${encodeURIComponent(p.clave)}`, { metodo: 'PUT', cuerpo: { valor } }),
    { invalidar: ['parametros'], exito: 'Parámetro actualizado.', errorEnFormulario: true },
  );
  const rango = `entre ${p.minimo} y ${p.maximo}`;
  return (
    <Fila
      onSubmit={(evento) => {
        evento.preventDefault();
        guardar.mutate();
      }}
    >
      <Campo
        etiqueta={p.descripcion}
        ayuda={p.tipo === 'entero' ? `Número entero ${rango}.` : `Hasta 10 números enteros ${rango}, separados por comas.`}
        error={guardar.error ? mensajeDeError(guardar.error) : undefined}
      >
        <Entrada
          inputMode={p.tipo === 'entero' ? 'numeric' : 'text'}
          value={valor}
          readOnly={!puedeEditar}
          onChange={(e) => setValor(e.target.value)}
        />
      </Campo>
      {puedeEditar && (
        <Boton type="submit" variante="secundario" ocupado={guardar.isPending} disabled={valor.trim() === p.valor}>
          Guardar
        </Boton>
      )}
    </Fila>
  );
}
