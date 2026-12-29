import {
  Bell,
  Blocks,
  ChartColumn,
  Clock,
  Folder,
  ListChecks,
  Monitor,
  ScrollText,
  Settings,
  ShieldCheck,
  SlidersHorizontal,
  Tag,
  TicketCheck,
  UserCheck,
  Users,
  Wrench,
  type LucideIcon,
} from 'lucide-react';

/**
 * Ruta de cada módulo con pantalla propia. Está en el código porque cada ruta necesita una pantalla programada;
 * el nombre, el icono, el orden y la visibilidad los define el superadministrador en Configuración.
 */
export const PANTALLAS: Record<string, string> = {
  incidencias: '/incidencias',
  panel: '/panel',
  usuarios: '/usuarios',
  auditoria: '/auditoria',
  configuracion: '/configuracion',
  'configuracion.roles': '/configuracion/roles',
  'configuracion.modulos': '/configuracion/modulos',
  'configuracion.parametros': '/configuracion/parametros',
};

/** Iconos que se pueden elegir. Los códigos son los de IconosModulo en el backend. */
export const ICONOS: Record<string, { texto: string; Icono: LucideIcon }> = {
  incidencia: { texto: 'Incidencia', Icono: TicketCheck },
  grafico: { texto: 'Gráfico', Icono: ChartColumn },
  usuarios: { texto: 'Usuarios', Icono: Users },
  responsable: { texto: 'Responsable', Icono: UserCheck },
  registro: { texto: 'Registro', Icono: ScrollText },
  ajustes: { texto: 'Ajustes', Icono: Settings },
  modulos: { texto: 'Módulos', Icono: Blocks },
  escudo: { texto: 'Escudo', Icono: ShieldCheck },
  controles: { texto: 'Controles', Icono: SlidersHorizontal },
  estados: { texto: 'Estados', Icono: ListChecks },
  carpeta: { texto: 'Carpeta', Icono: Folder },
  campana: { texto: 'Campana', Icono: Bell },
  herramienta: { texto: 'Herramienta', Icono: Wrench },
  reloj: { texto: 'Reloj', Icono: Clock },
  etiqueta: { texto: 'Etiqueta', Icono: Tag },
  monitor: { texto: 'Monitor', Icono: Monitor },
};

export const iconoDe = (codigo: string): LucideIcon => ICONOS[codigo]?.Icono ?? Folder;
