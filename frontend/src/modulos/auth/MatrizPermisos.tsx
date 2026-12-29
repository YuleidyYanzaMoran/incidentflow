'use client';

import { Casilla } from '@/componentes/ui/Campos';
import { Celda, Tabla } from '@/componentes/ui/Tabla';
import type { Accion, Permiso } from '@/lib/tipos';

const ACCIONES: { accion: Accion; texto: string }[] = [
  { accion: 'lectura', texto: 'Ver' },
  { accion: 'escritura', texto: 'Crear' },
  { accion: 'actualizacion', texto: 'Modificar' },
  { accion: 'eliminacion', texto: 'Eliminar' },
];

export interface FilaPermiso {
  modulo: string;
  nombre: string;
  /** Lo máximo que se puede conceder en ese módulo. */
  maximo: Permiso;
}

interface Props {
  filas: FilaPermiso[];
  valor: Permiso[];
  soloLectura?: boolean;
  alCambiar: (valor: Permiso[]) => void;
}

const SIN_PERMISOS = { lectura: false, escritura: false, actualizacion: false, eliminacion: false };

/** Sin ver un módulo no se puede hacer nada en él: "Ver" se activa y se quita junto con las demás. */
function alternar(permiso: Permiso, accion: Accion, activa: boolean): Permiso {
  if (accion === 'lectura' && !activa) return { ...SIN_PERMISOS, modulo: permiso.modulo };
  return { ...permiso, lectura: true, [accion]: activa };
}

export function MatrizPermisos({ filas, valor, soloLectura = false, alCambiar }: Props) {
  return (
    <Tabla columnas={['Módulo', ...ACCIONES.map((a) => a.texto)]}>
      {filas.map(({ modulo, nombre, maximo }) => {
        const permiso = valor.find((p) => p.modulo === modulo) ?? { modulo, ...SIN_PERMISOS };
        return (
          <tr key={modulo}>
            <Celda columna="Módulo">{nombre}</Celda>
            {ACCIONES.map(({ accion, texto }) => (
              <Celda key={accion} columna={texto}>
                {maximo[accion] ? (
                  <Casilla
                    aria-label={`${nombre}: ${texto}`}
                    checked={permiso[accion]}
                    disabled={soloLectura}
                    onChange={(e) =>
                      alCambiar([...valor.filter((p) => p.modulo !== modulo), alternar(permiso, accion, e.target.checked)])
                    }
                  />
                ) : (
                  <span aria-label="No disponible">—</span>
                )}
              </Celda>
            ))}
          </tr>
        );
      })}
    </Tabla>
  );
}
