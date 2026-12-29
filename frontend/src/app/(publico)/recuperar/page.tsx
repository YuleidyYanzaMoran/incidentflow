'use client';

import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { PieAcceso, TarjetaAcceso } from '@/componentes/disposicion/TarjetaAcceso';
import { Boton } from '@/componentes/ui/Boton';
import { Campo, Entrada, EntradaClave, Formulario, Mensaje, REGLAS_CLAVE, REGLAS_CORREO } from '@/componentes/ui/Campos';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';

interface Solicitud {
  solicitud_id: string;
  mensaje: string;
}

export default function PaginaRecuperar() {
  const [solicitud, setSolicitud] = useState<Solicitud | null>(null);
  return (
    <TarjetaAcceso
      titulo="Recuperar contraseña"
      detalle={solicitud ? undefined : 'Le enviaremos un código de verificación a su correo.'}
    >
      {solicitud ? (
        <PasoCodigo solicitud={solicitud} otroCodigo={() => setSolicitud(null)} />
      ) : (
        <PasoCorreo alEnviar={setSolicitud} />
      )}
      <PieAcceso>
        <Link href="/login">Volver a iniciar sesión</Link>
      </PieAcceso>
    </TarjetaAcceso>
  );
}

function PasoCorreo({ alEnviar }: { alEnviar: (solicitud: Solicitud) => void }) {
  const { register, handleSubmit, formState } = useForm<{ correo: string }>();
  const solicitar = useAccion(
    ({ correo }: { correo: string }) =>
      api<Solicitud>('/auth/recuperar', { metodo: 'POST', publica: true, cuerpo: { correo: correo.trim() } }),
    { errorEnFormulario: true, alTerminar: alEnviar },
  );
  return (
    <Formulario onSubmit={handleSubmit((datos) => solicitar.mutate(datos))} noValidate>
      {solicitar.error && <Mensaje>{mensajeDeError(solicitar.error)}</Mensaje>}
      <Campo etiqueta="Correo" error={formState.errors.correo?.message}>
        <Entrada
          type="email"
          autoComplete="username"
          autoFocus
          aria-invalid={!!formState.errors.correo}
          {...register('correo', REGLAS_CORREO)}
        />
      </Campo>
      <Boton type="submit" ancho ocupado={solicitar.isPending}>
        Enviar código
      </Boton>
    </Formulario>
  );
}

interface DatosCodigo {
  codigo: string;
  clave_nueva: string;
}

function PasoCodigo({ solicitud, otroCodigo }: { solicitud: Solicitud; otroCodigo: () => void }) {
  const router = useRouter();
  const { register, handleSubmit, formState } = useForm<DatosCodigo>();
  const confirmar = useAccion(
    (datos: DatosCodigo) =>
      api('/auth/recuperar/confirmar', {
        metodo: 'POST',
        publica: true,
        cuerpo: { solicitud_id: solicitud.solicitud_id, codigo: datos.codigo.trim(), clave_nueva: datos.clave_nueva },
      }),
    { errorEnFormulario: true, exito: 'Contraseña cambiada. Ya puede entrar.', alTerminar: () => router.push('/login') },
  );
  return (
    <Formulario onSubmit={handleSubmit((datos) => confirmar.mutate(datos))} noValidate>
      {confirmar.error ? <Mensaje>{mensajeDeError(confirmar.error)}</Mensaje> : <Mensaje tipo="info">{solicitud.mensaje}</Mensaje>}
      <Campo etiqueta="Código de 6 dígitos" error={formState.errors.codigo?.message}>
        <Entrada
          inputMode="numeric"
          autoComplete="one-time-code"
          autoFocus
          aria-invalid={!!formState.errors.codigo}
          {...register('codigo', { pattern: { value: /^\s*\d{6}\s*$/, message: 'El código tiene 6 dígitos.' }, required: 'Escriba el código.' })}
        />
      </Campo>
      <Campo
        etiqueta="Contraseña nueva"
        error={formState.errors.clave_nueva?.message}
        ayuda="Al menos 8 caracteres, con mayúsculas, minúsculas y números."
      >
        <EntradaClave autoComplete="new-password" aria-invalid={!!formState.errors.clave_nueva} {...register('clave_nueva', REGLAS_CLAVE)} />
      </Campo>
      <Boton type="submit" ancho ocupado={confirmar.isPending}>
        Cambiar contraseña
      </Boton>
      <Boton variante="fantasma" ancho onClick={otroCodigo}>
        Pedir otro código
      </Boton>
    </Formulario>
  );
}
