# Caso de análisis: Gestión de Incidencias

Este documento es una propuesta para el escenario logístico del examen. No describe funcionalidades adicionales implementadas en la aplicación práctica de tickets.

## Requerimientos

1. El operador puede crear una incidencia con entrega, motivo y evidencia.
2. El supervisor puede asignar responsable y cambiar el estado.
3. El sistema registra cada cambio con usuario, fecha, valor anterior y nuevo.
4. Se puede consultar el historial por incidencia y por entrega.
5. La API expone operaciones para el portal web y consumidores terceros.
6. Objetivo de capacidad: soportar 10.000 incidencias diarias con p95 de lectura menor a 500 ms, pendiente de validación mediante una prueba de carga representativa.
7. Toda llamada requiere autenticación y autorización por rol.
8. Los datos sensibles se cifran en tránsito y se auditan accesos relevantes.

## Supuestos y preguntas abiertas

Supongo que existe un identificador único de entrega, que el portal Java necesita una interfaz de solo lectura, que los roles se administran en un IdP corporativo y que la retención de auditoría está regulada por la compañía. También supongo que el ownership de una incidencia puede derivarse del responsable o de la unidad operativa asignada.

Preguntas: ¿cuál es el SLA por tipo de incidencia? ¿Qué estados y transiciones exactos existen? ¿Qué campos expone el legado y con qué disponibilidad? ¿Se requiere adjuntar fotos y cuál es su retención? ¿Qué proveedor OIDC y roles son oficiales? ¿Qué datos deben anonimizarse? ¿Qué consumidores necesitan eventos en tiempo real?

## Propuesta técnica

### Estado de verificación del rendimiento

El objetivo de 10.000 incidencias diarias y p95 de lectura menor a 500 ms no está verificado para este caso. `db/03_performance.md` documenta índices y un método de medición, pero no constituye evidencia de cumplimiento.

Se ejecutó una medición preliminar sobre la API de tickets existente, con 10.000 lecturas autenticadas de `GET /api/tickets?page=1&pageSize=8` y 100 solicitudes concurrentes. El resultado fue 10.000 respuestas HTTP 200, p95 de 39,20 ms, p99 de 64,53 ms y máximo de 1.110,67 ms. La base contenía solo 5 tickets y la API no implementa el dominio logístico de incidencias, por lo que esta medición es una línea base y no valida el requisito del caso.

Antes de declarar el requisito cumplido se debe ejecutar una prueba sobre la solución de incidencias con datos representativos, volumen equivalente a 10.000 incidencias diarias, concurrencia y picos definidos, y medir p50/p95/p99, tasa de errores, throughput, CPU, memoria, lecturas lógicas y planes de ejecución. Hasta conservar ese informe con fecha, versión y configuración, el valor debe tratarse como objetivo de aceptación pendiente.

Un monolito modular .NET detrás de un API Gateway expone un módulo de incidencias. El Gateway termina TLS, aplica rate limit y enruta; un BFF separado adapta las respuestas solo para el front Angular, mientras que los consumidores terceros usan la API versionada. SQL Server es la base principal y contiene las incidencias y una tabla append-only de auditoría con índices por incidencia, entrega y fecha. El cambio de negocio y su auditoría se escriben en la misma transacción; el patrón outbox publica después eventos versionados para integraciones sin convertir el broker en el registro de auditoría.

El almacenamiento de objetos conserva las evidencias con identificadores generados por el sistema, límites de tamaño, tipos permitidos, análisis antimalware y lifecycle de retención. Un adaptador del legado consulta su API o endpoint de lectura con timeout, circuit breaker, caché corta y una respuesta degradada explícita cuando el legado no está disponible.

El front Angular usa rutas por rol, formularios tipados y estados de carga/error. La autenticación OIDC emite JWT de corta duración; el Gateway y la API validan firma, issuer, audience, expiración y scopes, y la API aplica autorización por roles y ownership. Todas las comunicaciones usan TLS, incluidas las conexiones con la base, el legado, el broker y el almacenamiento de objetos. Se validan payloads, límites, tipos de archivo y se evita registrar PII. Logs estructurados, métricas RED, trazas OpenTelemetry, correlation ID y alertas cubren observabilidad; los accesos relevantes también quedan auditados.

## ADR 1: monolito modular

**Contexto:** 10.000 incidencias/día no justifican distribuir el dominio desde el día uno.
**Decisión:** iniciar con monolito modular y contratos de integración explícitos.
**Consecuencia:** despliegue simple y consistencia transaccional; se requiere disciplina para no acoplar módulos. Se puede extraer un módulo cuando el volumen o el ownership lo justifique.

## ADR 2: OIDC/JWT

**Contexto:** web y terceros necesitan autenticación interoperable y roles.
**Decisión:** validar JWT emitidos por el IdP corporativo en el Gateway y en la API, con scopes, roles, expiración y rotación automática de claves mediante JWKS.
**Consecuencia:** no se almacenan contraseñas y se centraliza el ciclo de vida; existe dependencia del IdP y debe definirse revocación/rotación de claves.

## Sprint de dos semanas

| Historia                                                                      | Estimación | Aceptación                                                                                             |
| ----------------------------------------------------------------------------- | ---------: | ------------------------------------------------------------------------------------------------------ |
| Como operador quiero crear una incidencia para registrar una entrega fallida. |          M | Entrega, motivo y evidencia son obligatorios; se validan límites y tipos; inicia en `Open`.            |
| Como supervisor quiero asignar una incidencia para distribuir trabajo.        |          S | Solo `Supervisor`; responsable válido; el cambio queda auditado con actor, fecha y valores anterior/nuevo. |
| Como supervisor quiero cambiar estado para controlar el flujo.                |          M | Solo transiciones permitidas; se devuelve `409` si no; el cambio y sus valores quedan auditados.       |
| Como usuario quiero consultar incidencias filtradas para priorizar.           |          M | Filtros, paginación, orden e índice por entrega responden dentro del SLA p95 de 500 ms.               |
| Como auditor quiero consultar el historial para investigar cambios.           |          M | Consulta por incidencia y entrega; cada evento incluye actor, fecha, campo, valor anterior y nuevo.   |
| Como tercero quiero consumir la API para integrar operaciones.                |          L | OAuth scope, contrato versionado, TLS, rate limit y errores documentados.                              |
| Como soporte quiero ver métricas y trazas para diagnosticar.                  |          M | Correlation ID, métricas RED, trazas y dashboards básicos están disponibles.                          |
| Como seguridad quiero proteger todos los endpoints.                           |          S | Sin JWT válido responde `401`; sin rol/scope responde `403`; los accesos relevantes se auditan.        |

Riesgos: contrato del legado incompleto, definición tardía de roles, picos superiores al supuesto, indisponibilidad del legado y datos de evidencia excediendo almacenamiento. Mitigaciones: spike de integración en el día 1, revisión de permisos con negocio, prueba de carga con volumen y concurrencia pico antes del cierre, timeout/circuit breaker, y límites, análisis antimalware y lifecycle en el almacenamiento de objetos.
