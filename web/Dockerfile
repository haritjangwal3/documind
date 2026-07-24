# Build context is web/ (see docker-compose.yml).

FROM node:22-alpine AS build
WORKDIR /app

COPY package*.json ./
RUN npm ci

COPY . .

# Vite inlines VITE_* variables into the bundle at build time, so it has to be supplied here,
# not as a runtime container env var - the compose file passes this in via `args:`.
ARG VITE_API_BASE_URL=http://localhost:5090
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL
RUN npm run build

FROM nginx:1.27-alpine AS runtime
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
