# Decisiones backend

- Se usa .NET 8 porque la sección específica del examen lo solicita, aunque las instrucciones generales mencionan .NET 6.
- La API separa API, Application, Domain e Infrastructure para hacer visible el flujo sin introducir mediadores innecesarios.
- SQL Server + EF Core es el proveedor principal; SQLite sigue disponible como alternativa explícita. `EdenredTest` queda separado de `SupportTicketsApp`.
- Los DTOs y DataAnnotations evitan overposting y validan los límites antes de persistir.
- El middleware convierte errores conocidos a ProblemDetails; las excepciones inesperadas se registran sin filtrar trazas.
- `X-User` identifica al usuario de demostración, pero el cliente puede modificarlo y no autentica ni autoriza; se propone `JwtBearer` con un IdP OIDC corporativo, roles y políticas cuando exista esa infraestructura.
- La transición de estado vive en la entidad de dominio para que la regla no dependa del controlador.
- Los límites de campos y los valores del contrato se centralizan solo donde son estables y reutilizados.
- Las migraciones EF se ejecutan con `Database:InitializeSchema=true`; no se usa `EnsureCreated`. SQLite histórico puede abrirse con la inicialización desactivada.
- Compose crea SQL Server con credenciales externas, healthcheck, volumen propio y `TrustServerCertificate=True` limitado al desarrollo.
