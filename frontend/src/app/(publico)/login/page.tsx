'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { PieAcceso, TarjetaAcceso } from '@/componentes/disposicion/TarjetaAcceso';
import { Boton } from '@/componentes/ui/Boton';
import { Campo, Entrada, EntradaClave, Formulario, Mensaje } from '@/componentes/ui/Campos';
import { api, ErrorApi, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { obtenerDispositivo } from '@/lib/dispositivo';
import { abrirSesion, useSesion } from '@/lib/sesion';
import type { SesionIniciada } from '@/modulos/auth/tipos';

interface Datos {
  correo: string;
  clave: string;
}

export default function PaginaLogin() {
  const motivo = useSesion((s) => s.motivoCierre);
  const { register, handleSubmit, formState } = useForm<Datos>();
  const [espera, setEspera] = useState(0);
  const suspendido = espera > 0;

  const entrar = useAccion(
    (datos: Datos) =>
      api<SesionIniciada>('/auth/login', { metodo: 'POST', publica: true, cuerpo: { ...datos, ...obtenerDispositivo() } }),
    { errorEnFormulario: true, alTerminar: abrirSesion },
  );

  useEffect(() => {
    if (!suspendido) return;
    const reloj = setInterval(() => setEspera((s) => Math.max(0, s - 1)), 1000);
    return () => clearInterval(reloj);
  }, [suspendido]);

  const enviar = handleSubmit((datos) =>
    entrar.mutate(datos, {
      onError: (error) => setEspera(error instanceof ErrorApi ? (error.esperaSegundos ?? 0) : 0),
    }),
  );

  return (
    <TarjetaAcceso titulo="Iniciar sesión" detalle="Entre con su correo y su contraseña.">
      <Formulario onSubmit={enviar} noValidate>
        {motivo && !entrar.error && <Mensaje tipo="aviso">{motivo}</Mensaje>}
        {entrar.error && <Mensaje>{mensajeDeError(entrar.error)}</Mensaje>}
        <Campo etiqueta="Correo" error={formState.errors.correo?.message}>
          <Entrada
            type="email"
            autoComplete="username"
            autoFocus
            aria-invalid={!!formState.errors.correo}
            {...register('correo', { required: 'Escriba su correo.' })}
          />
        </Campo>
        <Campo etiqueta="Contraseña" error={formState.errors.clave?.message}>
          <EntradaClave
            autoComplete="current-password"
            aria-invalid={!!formState.errors.clave}
            {...register('clave', { required: 'Escriba su contraseña.' })}
          />
        </Campo>
        <Boton type="submit" ancho ocupado={entrar.isPending} disabled={suspendido}>
          {suspendido ? `Espere ${Math.floor(espera / 60)}:${String(espera % 60).padStart(2, '0')}` : 'Entrar'}
        </Boton>
      </Formulario>
      <PieAcceso>
        <Link href="/registro">Crear una cuenta</Link>
        <Link href="/recuperar">Olvidé mi contraseña</Link>
      </PieAcceso>
    </TarjetaAcceso>
  );
}
