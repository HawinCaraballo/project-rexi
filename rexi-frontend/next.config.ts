import type { NextConfig } from "next";
import createNextIntlPlugin from "next-intl/plugin";

const withNextIntl = createNextIntlPlugin("./src/i18n/request.ts");

// Despliegue en Azure: /api/v1 lo reenvía a la API interna src/app/api/v1/[...path]/route.ts,
// con la dirección de API_INTERNAL_URL leída en cada petición (la define el Bicep, no la imagen).
const nextConfig: NextConfig = {
  output: "standalone",
  cacheComponents: true,
  partialPrefetching: true,
  // Si la red falla al cambiar de pantalla, Next espera y reintenta en vez de sacar a la persona de la app (portería sin conexión, CU-1.09.11).
  experimental: { useOffline: true },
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
