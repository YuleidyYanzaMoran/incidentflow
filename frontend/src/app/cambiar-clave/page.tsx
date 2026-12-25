'use client';

import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { PantallaSesion } from '@/componentes/disposicion/PantallaSesion';
import { PieAcceso, TarjetaAcceso } from '@/componentes/disposicion/TarjetaAcceso';
import { Boton } from '@/componentes/ui/Boton';
import { Campo, EntradaClave, Formulario, Mensaje, REGLAS_CLAVE } from '@/componentes/ui/Campos';
import { api, mensajeDeError } from '@/lib/api';
import { useAccion } from '@/lib/consultas';
import { cerrarSesion, recargarPerfil, useSesion } from '@/lib/sesion';

interface Datos {
  clave_actual: string;
  clave_nueva: string;
  repetida: string;
}

export default function PaginaCambiarClave() {
  const router = useRouter();
  const { estado, perfil } = useSesion();
  const { register, handleSubmit, formState, getValues } = useForm<Datos>();
  const cambiar = useAccion(
    async ({ clave_actual, clave_nueva }: Datos) => {
      await api('/auth/cambiar-clave', { metodo: 'POST', cuerpo: { clave_actual, clave_nueva } });
      await recargarPerfil();
    },
    { errorEnFormulario: true, exito: 'Contraseña cambiada.', alTerminar: () => router.replace('/') },
  );

  useEffect(() => {
    if (estado === 'anonima') router.replace('/login');
  }, [estado, router]);

  if (!perfil) return <PantallaSesion />;
  const obligatorio = perfil.debe_cambiar_clave;
  const { errors } = formState;

  return (
    <TarjetaAcceso
      titulo="Cambiar contraseña"
      detalle={obligatorio ? 'Su contraseña es temporal. Elija una propia para continuar.' : 'Se cerrarán sus demás sesiones.'}
    >
      <Formulario onSubmit={handleSubmit((datos) => cambiar.mutate(datos))} noValidate>
        {cambiar.error && <Mensaje>{mensajeDeError(cambiar.error)}</Mensaje>}
        <Campo etiqueta={obligatorio ? 'Contraseña temporal' : 'Contraseña actual'} error={errors.clave_actual?.message}>
          <EntradaClave
            autoComplete="current-password"
            autoFocus
            aria-invalid={!!errors.clave_actual}
            {...register('clave_actual', { required: 'Escriba su contraseña actual.' })}
          />
        </Campo>
        <Campo
          etiqueta="Contraseña nueva"
          error={errors.clave_nueva?.message}
          ayuda="Al menos 8 caracteres, con mayúsculas, minúsculas y números."
        >
          <EntradaClave autoComplete="new-password" aria-invalid={!!errors.clave_nueva} {...register('clave_nueva', REGLAS_CLAVE)} />
        </Campo>
        <Campo etiqueta="Repita la contraseña nueva" error={errors.repetida?.message}>
          <EntradaClave
            autoComplete="new-password"
            aria-invalid={!!errors.repetida}
            {...register('repetida', { validate: (v) => v === getValues('clave_nueva') || 'Las contraseñas no coinciden.' })}
          />
        </Campo>
        <Boton type="submit" ancho ocupado={cambiar.isPending}>
          Cambiar contraseña
        </Boton>
        {obligatorio && (
          <Boton variante="fantasma" ancho onClick={() => void cerrarSesion().catch(() => undefined)}>
            Cerrar sesión
          </Boton>
        )}
      </Formulario>
      {!obligatorio && (
        <PieAcceso>
          <Link href="/">Volver</Link>
        </PieAcceso>
      )}
    </TarjetaAcceso>
  );
}
