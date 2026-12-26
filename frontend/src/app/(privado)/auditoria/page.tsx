'use client';

import { useState } from 'react';
import { EncabezadoPagina, Pestanas } from '@/componentes/ui/Superficies';
import { Cambios, Eventos, type Persona } from '@/modulos/auditoria/Listas';
import { RequiereModulo } from '@/modulos/auth/permisos';

type Seccion = 'cambios' | 'eventos';

const SECCIONES: { valor: Seccion; texto: string }[] = [
  { valor: 'cambios', texto: 'Cambios en los datos' },
  { valor: 'eventos', texto: 'Eventos' },
];

export default function PaginaAuditoria() {
  const [seccion, setSeccion] = useState<Seccion>('cambios');
  const [persona, setPersona] = useState<Persona | null>(null);
  const Lista = seccion === 'cambios' ? Cambios : Eventos;
  return (
    <RequiereModulo modulo="auditoria">
      <EncabezadoPagina titulo="Auditoría" detalle="Quién hizo qué y cuándo. Estas consultas también quedan registradas." />
      <Pestanas opciones={SECCIONES} valor={seccion} alCambiar={setSeccion} />
      <Lista persona={persona} alElegirPersona={setPersona} />
    </RequiereModulo>
  );
}
