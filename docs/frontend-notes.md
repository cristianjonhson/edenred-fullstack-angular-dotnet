# Frontend

## Ejecución

Requiere Node `>=20.19.0` para Angular 20. La compilación real fue ejecutada con `nvm use v24.19.0`; el alias global de nvm permaneció en Node 18. Ejecutar `npm install` y `npm start` dentro de `/frontend`. La URL de API está en `src/environments/environment.ts` y apunta a `http://localhost:5055`.

## Estructura

- `core/`: modelos, cliente HTTP, almacenamiento temporal del JWT, guard e interceptor Bearer.
- `features/auth/`: login de perfiles sintéticos locales y pantalla 403.
- `features/tickets/`: listado/filtrado/creación y detalle/comentarios/estado.
- Componentes standalone y rutas lazy para reducir código de arranque.

La UI distingue carga, lista vacía, validaciones y errores HTTP; utiliza formularios reactivos, labels y layout responsive. El perfil Agent puede consultar/crear/comentar; Supervisor también puede cambiar estados. El token vive solo en memoria: un refresh obliga a iniciar sesión de nuevo, evitando persistir bearer tokens en `localStorage`/`sessionStorage`. Las respuestas 401 limpian la sesión y vuelven a login; 403 llevan a la pantalla de acceso denegado. `npm test` cubre componentes y `npm run e2e` ejecuta Chromium contra API SQLite aislada.

## Mejoras futuras

1. Integración del cliente con el proveedor OIDC corporativo y renovación segura de tokens, idealmente mediante BFF/cookies HttpOnly.
2. Caché o estado compartido para evitar recargas al volver al listado.
3. Ampliar e2e con renovación, expiración y matrices de permisos adicionales.
