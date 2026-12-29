const fechaHora = new Intl.DateTimeFormat('es', { dateStyle: 'medium', timeStyle: 'short' });

export const formatearFecha = (iso: string | null | undefined) => (iso ? fechaHora.format(new Date(iso)) : '—');

/** Duración legible a partir de horas: "45 min", "6,5 h" o "3,2 días". */
export function formatearHoras(horas: number | null): string {
  if (horas === null) return '—';
  if (horas < 1) return `${Math.round(horas * 60)} min`;
  const numero = (valor: number) => valor.toLocaleString('es', { maximumFractionDigits: 1 });
  return horas < 48 ? `${numero(horas)} h` : `${numero(horas / 24)} días`;
}

/** Valor para un campo datetime-local, en la hora del navegador. */
export function aFechaLocal(fecha: Date): string {
  const local = new Date(fecha.getTime() - fecha.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 16);
}

/** "fecha_resolucion" → "Fecha resolucion". */
export const legible = (codigo: string) => (codigo.charAt(0).toUpperCase() + codigo.slice(1)).replaceAll('_', ' ');
