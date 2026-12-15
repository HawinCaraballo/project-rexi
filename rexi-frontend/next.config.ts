import type { NextConfig } from "next";
import createNextIntlPlugin from "next-intl/plugin";

const withNextIntl = createNextIntlPlugin("./src/i18n/request.ts");

// Despliegue en Azure: la API no es pública. El navegador llama a /api/v1 en el mismo origen del
// sitio y Next lo reenvía a la API interna (así la cookie de refresco SameSite=Strict funciona y no hay CORS).
// Se lee al compilar la imagen; si no está definida (local, demo), no se agrega ninguna regla.
const apiInternalUrl = process.env.API_INTERNAL_URL;

const nextConfig: NextConfig = {
  output: "standalone",
  async rewrites() {
    return apiInternalUrl ? [{ source: "/api/v1/:path*", destination: `${apiInternalUrl}/api/v1/:path*` }] : [];
  },
  cacheComponents: true,
  partialPrefetching: true,
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default withNextIntl(nextConfig);
