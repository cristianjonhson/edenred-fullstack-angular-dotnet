# Contexto y decisiones del proyecto

- **Problema:** construí una API REST para tickets y una pantalla Angular para operar el ciclo completo, además de entregar SQL Server y un análisis separado.
- **Arquitectura:** la API separa controladores, casos de uso, dominio y persistencia. Elegí esta división porque hace visible el flujo sin introducir complejidad de microservicios.
- **Flujo:** Angular obtiene un JWT local de Development/Test, el interceptor agrega Bearer; el controller valida DTO/claims, el servicio aplica reglas y EF Core persiste SQL Server por defecto o SQLite mediante configuración.
- **Reglas:** títulos/descripciones/comentarios tienen longitudes; la transición solo avanza Open, InProgress, Resolved y Closed y una transición inválida responde 409.
- **Errores:** middleware centralizado devuelve ProblemDetails sin stack trace; el front muestra estados de carga, vacío y mensajes para 400/401/403/404/500.
- **Seguridad:** DTOs evitan overposting, consultas EF son parametrizadas y CORS es configurable. JWT Bearer valida firma, issuer, audience, expiración y roles; el emisor sintético local está deshabilitado fuera de Development/Test. Producción requiere el IdP OIDC corporativo.
- **Persistencia:** SQL Server es la base principal de la API; SQLite es una alternativa independiente. `EdenredTest` se reserva para los scripts SQL Server del examen.
- **Pruebas:** existen pruebas xUnit de reglas, autorización HTTP y FKs, pruebas Angular, build/test backend/frontend, e2e Playwright con SQLite aislado y un flujo JWT SQL Server en base temporal.
- **Limitaciones:** la integración con el IdP OIDC corporativo y gestión productiva de secretos quedan antes de producción; no se migraron bases existentes.
