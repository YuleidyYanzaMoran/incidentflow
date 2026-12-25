import type { Permiso } from '@/lib/tipos';

export interface ModuloMenu {
  codigo: string;
  nombre: string;
  icono: string;
  /** Código del módulo que lo agrupa. */
  padre: string | null;
  posicion: number;
}

export interface Perfil {
  id: string;
  nombre: string;
  correo: string;
  rol: string;
  rol_nombre: string;
  es_administrativo: boolean;
  debe_cambiar_clave: boolean;
  permisos: Permiso[];
  /** Opciones del menú. */
  modulos: ModuloMenu[];
}

export interface SesionAbierta {
  id: string;
  dispositivo: string | null;
  ip: string | null;
  agente_usuario: string | null;
  inicio: string;
  ultimo_uso: string;
  es_actual: boolean;
}
