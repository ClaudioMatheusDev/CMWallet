# Build a partir da pasta frontend:
#   docker build -t cmwallet-frontend frontend

FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM node:22-alpine AS final
WORKDIR /app
ENV NODE_ENV=production \
    PORT=4000 \
    API_URL=http://api:8080
# Hosts aceitos pelo servidor Angular (proteção contra SSRF). Inclua o domínio público ao publicar.
ENV NG_ALLOWED_HOSTS=localhost

# O build do Angular empacota o servidor Express e suas dependências em dist/frontend/server.
COPY --from=build --chown=node:node /app/dist/frontend ./dist/frontend

USER node
EXPOSE 4000
CMD ["node", "dist/frontend/server/server.mjs"]
