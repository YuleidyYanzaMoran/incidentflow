'use client';

import Link from 'next/link';
import { useForm } from 'react-hook-form';
import { PieAcceso, TarjetaAcceso } from '@/componentes/disposicion/TarjetaAcceso';
import { Boton } from '@/componentes/ui/Boton';
import { Campo, Entrada, Formulario, Mensaje, REGLAS_CORREO } from '@/componentes/ui/Campos';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';

interface Datos {
  nombre: string;
  correo: string;
}

export default function PaginaRegistro() {
  const { register, handleSubmit, formState } = useForm<Datos>();
  const registrar = useAccion(
    (datos: Datos) =>
      api<{ mensaje: string }>('/auth/registro', {
        metodo: 'POST',
        publica: true,
        cuerpo: { nombre: datos.nombre, correo: datos.correo.trim() },
      }),
    { errorEnFormulario: true },
  );

  return (
    <TarjetaAcceso titulo="Crear una cuenta" detalle="Le enviaremos una contraseña temporal a su correo.">
      {registrar.data ? (
        <Mensaje tipo="info">{registrar.data.mensaje}</Mensaje>
      ) : (
        <Formulario onSubmit={handleSubmit((datos) => registrar.mutate(datos))} noValidate>
          {registrar.error && <Mensaje>{mensajeDeError(registrar.error)}</Mensaje>}
          <Campo etiqueta="Nombre completo" error={formState.errors.nombre?.message}>
            <Entrada
              autoComplete="name"
              autoFocus
              maxLength={150}
              aria-invalid={!!formState.errors.nombre}
              {...register('nombre', { validate: (v) => v.trim() !== '' || 'Escriba su nombre.' })}
            />
          </Campo>
          <Campo etiqueta="Correo" error={formState.errors.correo?.message} ayuda="Será su usuario para entrar.">
            <Entrada
              type="email"
              autoComplete="email"
              maxLength={254}
              aria-invalid={!!formState.errors.correo}
              {...register('correo', REGLAS_CORREO)}
            />
          </Campo>
          <Boton type="submit" ancho ocupado={registrar.isPending}>
            Crear cuenta
          </Boton>
        </Formulario>
      )}
      <PieAcceso>
        <Link href="/login">Volver a iniciar sesión</Link>
      </PieAcceso>
    </TarjetaAcceso>
  );
}
