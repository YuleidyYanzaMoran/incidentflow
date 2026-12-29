/** Valores del tema. Los colores apuntan a las variables de globales.css, que cambian entre claro y oscuro. */
export const tema = {
  color: {
    fondo: 'var(--fondo)',
    superficie: 'var(--superficie)',
    superficieAlta: 'var(--superficie-alta)',
    borde: 'var(--borde)',
    bordeFuerte: 'var(--borde-fuerte)',
    texto: 'var(--texto)',
    textoSuave: 'var(--texto-suave)',
    titulo: 'var(--titulo)',
    primario: 'var(--primario)',
    primarioFuerte: 'var(--primario-fuerte)',
    sobrePrimario: 'var(--sobre-primario)',
    exito: 'var(--exito)',
    aviso: 'var(--aviso)',
    peligro: 'var(--peligro)',
    peligroFondo: 'var(--peligro-fondo)',
    violeta: 'var(--violeta)',
    velo: 'var(--velo)',
  },
  radio: { chico: '6px', medio: '8px', grande: '12px', tarjeta: '16px' },
  sombra: '0 20px 25px -5px rgb(0 0 0 / 0.25)',
  movil: '@media (max-width: 768px)',
} as const;

export type Tono = 'primario' | 'exito' | 'aviso' | 'peligro' | 'violeta' | 'neutro';

export const colorDeTono: Record<Tono, string> = {
  primario: tema.color.primario,
  exito: tema.color.exito,
  aviso: tema.color.aviso,
  peligro: tema.color.peligro,
  violeta: tema.color.violeta,
  neutro: tema.color.textoSuave,
};

/** El color, casi transparente, para fondos y bordes suaves. */
export const suave = (color: string, porcentaje = 12) => `color-mix(in srgb, ${color} ${porcentaje}%, transparent)`;
