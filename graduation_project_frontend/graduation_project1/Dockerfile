FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . ./
ARG VITE_API_BASE_URL=/
ENV VITE_API_BASE_URL=${VITE_API_BASE_URL}
RUN npm run build

FROM nginx:alpine AS final

RUN apk add --no-cache ca-certificates

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
COPY docker-entrypoint.sh /docker-entrypoint.d/99-areatk-config.sh
RUN chmod +x /docker-entrypoint.d/99-areatk-config.sh

ENV BACKEND_INTERNAL_URL=https://areatk-api.runasp.net
ENV AREATK_API_BASE_URL=/
EXPOSE 80
