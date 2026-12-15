# Imagen de producción de rexi-frontend (Next.js standalone).
FROM node:24-alpine AS deps
WORKDIR /app
COPY package*.json ./
RUN npm ci

FROM node:24-alpine AS builder
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# Ambas se fijan al compilar (Next las incrusta): la API que ve el navegador y, si se usa el proxy
# de Next (Azure), la dirección interna a la que se reenvía /api/v1.
ARG NEXT_PUBLIC_API_URL=""
ARG API_INTERNAL_URL=""
ENV NEXT_PUBLIC_API_URL=$NEXT_PUBLIC_API_URL
ENV API_INTERNAL_URL=$API_INTERNAL_URL
ENV NEXT_TELEMETRY_DISABLED=1
RUN npm run build

FROM node:24-alpine AS runner
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1 PORT=3000 HOSTNAME=0.0.0.0
RUN addgroup -S rexi && adduser -S rexi -G rexi
COPY --from=builder /app/public ./public
COPY --from=builder --chown=rexi:rexi /app/.next/standalone ./
COPY --from=builder --chown=rexi:rexi /app/.next/static ./.next/static
USER rexi
EXPOSE 3000
CMD ["node", "server.js"]
