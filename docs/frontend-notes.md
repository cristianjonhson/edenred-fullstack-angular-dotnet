# Frontend

## Ejecución

Requiere Node `>=20.19.0` para Angular 20. La compilación real fue ejecutada con `nvm use v24.19.0`; el alias global de nvm permaneció en Node 18. Ejecutar `npm install` y `npm start` dentro de `/frontend`. La URL de API está en `src/environments/environment.ts` y apunta a `http://localhost:5055`.

## Estructura

- `core/`: modelos, cliente HTTP e interceptor `X-User`.
- `features/tickets/`: listado/filtrado/creación y detalle/comentarios/estado.
- Componentes standalone y rutas lazy para reducir código de arranque.

La UI distingue carga, lista vacía, validaciones y errores HTTP; utiliza formularios reactivos, labels y layout responsive. Las pruebas automatizadas cubren listado, estado vacío, validaciones, error/reintento, detalle y comentarios; no hay pruebas e2e.

## Mejoras futuras

1. Configuración de API por ambiente y autenticación OIDC real.
2. Caché o estado compartido para evitar recargas al volver al listado.
3. Tests de componentes y pruebas e2e del flujo crear-detalle-comentar.
