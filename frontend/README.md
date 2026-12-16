# Support Tickets Frontend

Cliente web Angular 20 para la aplicación Support Tickets. Se ejecuta como SPA standalone, consume la API REST mediante HTTP y mantiene el token JWT únicamente en memoria.

## Funcionalidades

- Login de desarrollo para perfiles `Agent` y `Supervisor`.
- Visualización del nombre y rol autenticados.
- Guard de rutas para exigir sesión.
- Interceptor Bearer para solicitudes HTTP.
- Redirección a login ante `401` y pantalla de acceso denegado ante `403`.
- Listado paginado y filtrado de tickets.
- Creación de tickets y comentarios.
- Controles de cambio de estado visibles para `Supervisor`.
- Diseño responsive para escritorio y móvil.

## Tecnologías

- Angular `20.3.x` standalone.
- TypeScript `~5.9.3`.
- RxJS `7.8.2`.
- Reactive Forms.
- Angular Router.
- Jasmine/Karma para pruebas unitarias.
- Playwright para E2E con Chromium.
- Nginx para servir el build Docker.

## Arquitectura

![Componentes C4 del frontend Angular](../docs/architecture-c4-frontend.png)

Fuente editable: [`../docs/architecture-c4-frontend.puml`](../docs/architecture-c4-frontend.puml). El diagrama técnico adicional está en [`../docs/architecture-frontend.puml`](../docs/architecture-frontend.puml).

El `Router` carga las features de forma lazy. `AuthGuard` protege las rutas de tickets, `AuthService` mantiene el token y los claims en memoria, y `authInterceptor` agrega el Bearer a las solicitudes y transforma respuestas `401/403` en navegación. La autorización real siempre se valida en la API; ocultar controles en la interfaz no sustituye la política del backend.

## Requisitos

- Node.js `>=20.19.0`.
- npm.
- Chrome/Chromium para `npm test`.
- Playwright instalado mediante las dependencias del proyecto para `npm run e2e`.
- API Support Tickets disponible en `http://localhost:5055` para desarrollo local.

Comprueba las versiones:

```bash
node --version
npm --version
```

## Instalación y desarrollo

Desde este directorio:

```bash
npm ci
npm start
```

La aplicación queda disponible en `http://localhost:4200`. El entorno de desarrollo usa por defecto:

```text
http://localhost:5055
```

La URL se define en `src/environments/environment.ts` y también puede sobreescribirse en runtime mediante `globalThis.__SUPPORT_TICKETS_API_URL__`.

Para ejecutar el frontend con Docker, usa el Compose de la raíz. Nginx sirve el build en `http://localhost:8080` y la API queda disponible en `http://localhost:5055`:

```bash
cd ..
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$(openssl rand -base64 48)}"
docker compose -f docker-compose.yml -f docker-compose.development.yml up -d --build
```

## Estructura

```text
src/
  app/
    core/
      auth.service.ts       sesión, claims y roles
      auth.guard.ts         protección de rutas
      auth.interceptor.ts   Bearer y tratamiento 401
    features/
      auth/                 login y acceso denegado
      tickets/              listado, detalle y comentarios
    app.routes.ts           rutas lazy
    app.component.ts        layout principal
  environments/             URL de la API
  styles.css                estilos globales
e2e/
  tickets.spec.ts           escenarios Playwright
angular.json                build, serve y Karma
playwright.config.ts        servidores temporales de E2E
```

## Autenticación

El frontend no genera ni valida credenciales reales. En Development/Test solicita a la API un token sintético:

```http
POST /api/auth/development-token
Content-Type: application/json

{"profile":"agent"}
```

Perfiles:

- `Agent`: consulta, creación y comentarios.
- `Supervisor`: permisos de Agent y cambio de estado.

El token se conserva en memoria. Al recargar la página se requiere iniciar sesión nuevamente; no se usa `localStorage` ni `sessionStorage` para el Bearer token.

En producción, el frontend debe integrarse con el flujo del IdP OIDC definido por la organización. No habilites el emisor sintético fuera de Development/Test.

## Comandos

```bash
npm run build
npm test
npm run e2e
```

### Build

Genera `dist/support-tickets`. El directorio `dist` es un artefacto local y no debe versionarse.

### Pruebas unitarias

`npm test` ejecuta Karma en ChromeHeadless sin modo watch. Cubre autenticación, interceptor, guard, componentes, formularios y permisos visuales.

### Pruebas E2E

`npm run e2e` levanta temporalmente:

- API .NET en el puerto `5059`.
- Frontend Angular en el puerto `4300`.
- SQLite en `/tmp/support-tickets-e2e.db`.

Los E2E no usan `SupportTicketsApp`, `EdenredTest` ni los contenedores Docker existentes. Cubren login Agent/Supervisor, listado, filtros, creación, comentarios, restricción `403`, controles de estado y logout.

## API esperada

La aplicación consume estas rutas principales:

| Método | Ruta | Uso |
| --- | --- | --- |
| `POST` | `/api/auth/development-token` | Login sintético local |
| `GET` | `/api/tickets` | Listado y filtros |
| `GET` | `/api/tickets/{id}` | Detalle |
| `POST` | `/api/tickets` | Crear ticket |
| `PUT` | `/api/tickets/{id}` | Editar ticket |
| `PATCH` | `/api/tickets/{id}/status` | Cambiar estado como Supervisor |
| `GET/POST` | `/api/tickets/{id}/comments` | Consultar/agregar comentarios |

Todos los endpoints salvo el token sintético requieren un JWT Bearer válido.

## Docker y Nginx

El `Dockerfile` usa una etapa Node para compilar Angular y una etapa Nginx para servir los archivos estáticos. La configuración de Nginx está en `nginx.conf`. El build final no contiene Node ni herramientas de desarrollo.

## Problemas frecuentes

- `ng: command not found`: ejecuta `npm ci` y usa `npx ng` o los scripts npm.
- Error de versión Node: instala Node `>=20.19.0`.
- `401`: verifica que la API esté en la URL configurada y que exista una sesión válida.
- `403`: la operación requiere perfil `Supervisor`.
- Error de CORS: agrega el origen del frontend a `Cors:Origins` en la API.
- E2E no inicia: confirma que los puertos `4300` y `5059` estén libres y que .NET 8 esté disponible.
