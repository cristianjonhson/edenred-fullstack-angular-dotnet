# Guía breve de entrevista

- **Problema:** construí una API REST para tickets y una pantalla Angular para operar el ciclo completo, además de entregar SQL Server y un análisis separado.
- **Arquitectura:** la API separa controladores, casos de uso, dominio y persistencia. Elegí esta división porque hace visible el flujo sin introducir complejidad de microservicios.
- **Flujo:** Angular usa `TicketsService` con `HttpClient`; el interceptor agrega `X-User` de demostración; el controller valida DTO, el servicio aplica reglas y EF Core persiste SQL Server por defecto o SQLite mediante configuración.
- **Reglas:** títulos/descripciones/comentarios tienen longitudes; la transición solo avanza Open, InProgress, Resolved y Closed y una transición inválida responde 409.
- **Errores:** middleware centralizado devuelve ProblemDetails sin stack trace; el front muestra estados de carga, vacío y mensajes para 400/404/500.
- **Seguridad:** DTOs evitan overposting, consultas EF son parametrizadas, CORS es configurable y `X-User` solo simula identidad. No lo presentaría como autenticación productiva; allí usaría OIDC/JWT y roles.
- **Persistencia:** SQL Server es la base principal de la API; SQLite es una alternativa independiente. `EdenredTest` se reserva para los scripts SQL Server del examen.
- **Pruebas:** existen pruebas xUnit de reglas de dominio, un smoke test Angular, build/test del backend, build/test Angular y flujos REST SQL Server verificados.
- **Limitaciones:** falta autenticación real, pruebas e2e, configuración runtime completa de API y gestión de secretos de producción. Son mejoras antes de producción.
