import { create } from 'zustand';

export const CLAVE_TEMA = 'incidentflow-tema';
const CLAVE_MENU = 'incidentflow-menu-contraido';

/** Se ejecuta antes de dibujar la página para aplicar el tema guardado sin parpadeo. */
export const SCRIPT_TEMA = `try{if(localStorage.getItem('${CLAVE_TEMA}')==='claro')document.documentElement.dataset.tema='claro'}catch{}`;

export function alternarTema() {
  const raiz = document.documentElement;
  const nuevo = raiz.dataset.tema === 'claro' ? 'oscuro' : 'claro';
  raiz.dataset.tema = nuevo;
  guardar(CLAVE_TEMA, nuevo);
}

interface EstadoMenu {
  contraido: boolean;
  abiertoEnMovil: boolean;
}

export const useMenu = create<EstadoMenu>(() => ({ contraido: leer(CLAVE_MENU) === 'si', abiertoEnMovil: false }));

export function alternarMenu() {
  const contraido = !useMenu.getState().contraido;
  useMenu.setState({ contraido });
  guardar(CLAVE_MENU, contraido ? 'si' : 'no');
}

export const mostrarMenuMovil = (abiertoEnMovil: boolean) => useMenu.setState({ abiertoEnMovil });

function leer(clave: string): string | null {
  try {
    return localStorage.getItem(clave);
  } catch {
    return null;
  }
}

function guardar(clave: string, valor: string) {
  try {
    localStorage.setItem(clave, valor);
  } catch {
    // Sin almacenamiento, la preferencia dura hasta recargar.
  }
}
