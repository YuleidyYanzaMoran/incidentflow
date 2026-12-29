import { QueryClient, useMutation } from '@tanstack/react-query';
import { toast } from 'sonner';
import { ErrorApi, mensajeDeError } from './api';

export const clienteConsultas = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 15_000,
      // Solo se reintenta lo que puede arreglarse solo: la red o el servidor.
      retry: (veces, error) => veces < 2 && (!(error instanceof ErrorApi) || error.estado === 0 || error.estado >= 502),
    },
  },
});

interface OpcionesAccion<R> {
  /** Consultas que hay que volver a pedir, por la primera parte de su clave. */
  invalidar?: string[];
  exito?: string;
  /** El formulario muestra el error; si no, aparece un aviso. */
  errorEnFormulario?: boolean;
  alTerminar?: (resultado: R) => void;
}

/** Acción que modifica datos: avisa del resultado y refresca lo que cambió. */
export function useAccion<D = void, R = unknown>(ejecutar: (datos: D) => Promise<R>, opciones: OpcionesAccion<R> = {}) {
  return useMutation({
    mutationFn: ejecutar,
    onSuccess: async (resultado) => {
      await Promise.all((opciones.invalidar ?? []).map((clave) => clienteConsultas.invalidateQueries({ queryKey: [clave] })));
      if (opciones.exito) toast.success(opciones.exito);
      opciones.alTerminar?.(resultado);
    },
    onError: (error) => {
      if (!opciones.errorEnFormulario) toast.error(mensajeDeError(error));
    },
  });
}
