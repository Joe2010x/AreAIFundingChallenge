# --- build ------------------------------------------------------------------
FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json* ./
RUN npm ci --no-audit --no-fund || npm install --no-audit --no-fund

COPY . .
RUN npm run build

# --- runtime (nginx) --------------------------------------------------------
FROM nginx:alpine AS runtime

# nginx:alpine's entrypoint renders /etc/nginx/templates/*.template -> conf.d/
# using envsubst, substituting only variables that exist in the environment.
# API_SCHEME + API_UPSTREAM (host:port, no scheme) default to the docker-compose
# service (`http` + `api:8080`); override them for a standalone container
# (http + host.docker.internal:5080) or Azure ACA (https + <api-fqdn>:443).
ENV API_SCHEME=http
ENV API_UPSTREAM=api:8080

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/templates/default.conf.template

EXPOSE 80
