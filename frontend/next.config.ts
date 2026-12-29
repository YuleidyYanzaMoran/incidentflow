import type { NextConfig } from 'next';

const enDesarrollo = process.env.NODE_ENV === 'development';

const configuracion: NextConfig = {
  compiler: { styledComponents: true },
  poweredByHeader: false,
  // En los contenedores, Nginx envía /api al backend. Con "npm run dev" no hay Nginx y lo hace Next.
  async rewrites() {
    if (!enDesarrollo) return [];
    const backend = process.env.BACKEND_DEV_URL ?? 'http://127.0.0.1:18080';
    return [{ source: '/api/:ruta*', destination: `${backend}/api/:ruta*` }];
  },
};

export default configuracion;
