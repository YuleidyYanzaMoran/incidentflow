import Link from 'next/link';
import { EstadoVacio } from '@/componentes/ui/Estados';

export default function NoEncontrada() {
  return (
    <EstadoVacio titulo="Esta página no existe" detalle="Puede que el enlace esté incompleto o ya no sirva.">
      <Link href="/" style={{ color: 'var(--primario)' }}>
        Ir al inicio
      </Link>
    </EstadoVacio>
  );
}
