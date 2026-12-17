# Imagen de producción de rexi-frontend (Next.js standalone).
FROM node:24-alpine AS deps
WORKDIR /app
COPY package*.json ./
RUN npm ci

FROM node:24-alpine AS builder
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# La API que ve el navegador se fija al compilar (Next la incrusta). En Azure es /api/v1 en el mismo sitio;
# la dirección interna a la que se reenvía es API_INTERNAL_URL, que se lee al ejecutar (la define el Bicep).
ARG NEXT_PUBLIC_API_URL=""
ENV NEXT_PUBLIC_API_URL=$NEXT_PUBLIC_API_URL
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
