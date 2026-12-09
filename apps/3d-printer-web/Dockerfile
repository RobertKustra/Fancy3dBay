FROM node:24-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginxinc/nginx-unprivileged:stable-alpine AS runtime

# The base image lags behind Alpine security fixes and pins nginx (and its unused modules) to one version.
USER root
RUN apk del --no-cache nginx-module-geoip nginx-module-image-filter nginx-module-njs nginx-module-xslt \
    && apk add --no-cache nginx \
    && apk upgrade --no-cache
USER nginx

COPY nginx/default.conf /etc/nginx/conf.d/default.conf
COPY nginx/config.js.template /etc/nginx/config.js.template
COPY --chmod=755 nginx/40-render-config.sh /docker-entrypoint.d/40-render-config.sh
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 8080
