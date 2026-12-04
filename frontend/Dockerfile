# syntax=docker/dockerfile:1
#
# Build the SPA and serve the static bundle from nginx, which also reverse
# proxies /api to the backend container. That keeps the browser on a single
# origin in production exactly as the Vite proxy does in development, so CORS
# never enters the picture.
#
#   docker build -t agenda-web ./frontend

# ---------- build ----------
FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
# `npm run build` runs vue-tsc first: a type error fails the image build.
RUN npm run build

# ---------- runtime ----------
FROM nginx:1.29-alpine AS final

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=3s --retries=5 \
  CMD wget -q -O /dev/null http://127.0.0.1:8080/ || exit 1
