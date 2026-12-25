import type { Permiso } from '@/lib/tipos';

export interface Perfil {
  id: string;
  nombre: string;
  correo: string;
  rol: string;
  rol_nombre: string;
  es_administrativo: boolean;
  debe_cambiar_clave: boolean;
  permisos: Permiso[];
  modulos: { codigo: string; nombre: string; posicion: number }[];
}

export interface SesionIniciada {
  token_acceso: string;
  expira: string;
  usuario: Perfil;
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
