# ---- Stage 1: build. Node and all the dev tools. Thrown away after the build; only the built files are kept. ----
FROM node:26.13-alpine AS build
WORKDIR /app

# The package files first, alone: the install layer is rebuilt only when the packages change.
COPY package.json package-lock.json ./
# npm ci installs exactly what package-lock.json says (and fails if it does not match package.json).
RUN npm ci

# Then the code (changes often, so it comes after the install).
COPY . .
# "ng build": the production configuration is the default. The result is in dist/client/browser.
RUN npm run build

# ---- Stage 2: run. Only nginx and the built files. No Node, no node_modules, no source code. ----
FROM nginx:1.30-alpine AS runtime

# Files in /etc/nginx/templates/*.template are filled with the container's environment variables when it starts
# (${API_UPSTREAM} becomes http://api:8080) and written to /etc/nginx/conf.d/default.conf.
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template

# The folder nginx serves.
COPY --from=build /app/dist/client/browser /usr/share/nginx/html
