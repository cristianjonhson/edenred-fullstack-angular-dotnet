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

Supongo que existe un identificador único de entrega, que el portal Java permite una interfaz de solo lectura, que los roles se administran en un IdP corporativo y que la retención de auditoría es regulada por la compañía.

Preguntas: ¿cuál es el SLA por tipo de incidencia? ¿Qué estados y transiciones exactos existen? ¿Qué campos expone el legado y con qué disponibilidad? ¿Se requiere adjuntar fotos y cuál es su retención? ¿Qué proveedor OIDC y roles son oficiales? ¿Qué datos deben anonimizarse? ¿Qué consumidores necesitan eventos en tiempo real?

## Propuesta técnica

### Estado de verificación del rendimiento

El objetivo de 10.000 incidencias diarias y p95 de lectura menor a 500 ms no está verificado para este caso. `db/03_performance.md` documenta índices y un método de medición, pero no constituye evidencia de cumplimiento.

Se ejecutó una medición preliminar sobre la API de tickets existente, con 10.000 lecturas autenticadas de `GET /api/tickets?page=1&pageSize=8` y 100 solicitudes concurrentes. El resultado fue 10.000 respuestas HTTP 200, p95 de 39,20 ms, p99 de 64,53 ms y máximo de 1.110,67 ms. La base contenía solo 5 tickets y la API no implementa el dominio logístico de incidencias, por lo que esta medición es una línea base y no valida el requisito del caso.

Antes de declarar el requisito cumplido se debe ejecutar una prueba sobre la solución de incidencias con datos representativos, volumen equivalente a 10.000 incidencias diarias, concurrencia y picos definidos, y medir p50/p95/p99, tasa de errores, throughput, CPU, memoria, lecturas lógicas y planes de ejecución. Hasta conservar ese informe con fecha, versión y configuración, el valor debe tratarse como objetivo de aceptación pendiente.

Un monolito modular .NET detrás de API Gateway expone un módulo de incidencias y un BFF para el front. PostgreSQL/SQL Server guarda incidencias y una tabla append-only de auditoría; almacenamiento de objetos guarda evidencias. Un adaptador de legado consulta su API/endpoint de lectura con timeout, circuit breaker y caché corta. Para integraciones y auditoría no bloqueante se usa un broker con eventos versionados y outbox transaccional.

El front Angular usa rutas por rol, formularios tipados y estados de carga/error. Autenticación OIDC emite JWT de corta duración; la API valida firma, issuer, audience y scopes, y aplica autorización por roles y ownership. Se validan payloads, límites, tipos de archivo y se evita registrar PII. Logs estructurados, métricas RED, trazas OpenTelemetry, correlation ID y alertas cubren observabilidad.

## ADR 1: monolito modular

**Contexto:** 10.000 incidencias/día no justifican distribuir el dominio desde el día uno.
**Decisión:** iniciar con monolito modular y contratos de integración explícitos.
**Consecuencia:** despliegue simple y consistencia transaccional; se requiere disciplina para no acoplar módulos. Se puede extraer un módulo cuando el volumen o el ownership lo justifique.

## ADR 2: OIDC/JWT

**Contexto:** web y terceros necesitan autenticación interoperable y roles.
**Decisión:** validar JWT emitidos por el IdP corporativo en el Gateway/API, con scopes y roles.
**Consecuencia:** no se almacenan contraseñas y se centraliza el ciclo de vida; existe dependencia del IdP y debe definirse revocación/rotación de claves.

## Sprint de dos semanas

| Historia                                                                      | Estimación | Aceptación                                                    |
| ----------------------------------------------------------------------------- | ---------: | ------------------------------------------------------------- |
| Como operador quiero crear una incidencia para registrar una entrega fallida. |          M | Campos requeridos validados; aparece con estado inicial Open. |
| Como supervisor quiero asignar una incidencia para distribuir trabajo.        |          S | Solo rol supervisor; queda auditado.                          |
| Como supervisor quiero cambiar estado para controlar el flujo.                |          M | Solo transiciones permitidas; se devuelve 409 si no.          |
| Como usuario quiero consultar incidencias filtradas para priorizar.           |          M | Filtros, paginación y orden responden dentro del SLA.         |
| Como auditor quiero consultar el historial para investigar cambios.           |          M | Cada evento incluye actor, fecha y valores.                   |
| Como tercero quiero consumir la API para integrar operaciones.                |          L | OAuth scope, contrato versionado y rate limit documentados.   |
| Como soporte quiero ver métricas y trazas para diagnosticar.                  |          M | Correlation ID visible en logs y dashboards básicos.          |

Riesgos: contrato del legado incompleto, definición tardía de roles, picos superiores al supuesto y datos de evidencia excediendo almacenamiento. Mitigaciones: spike de integración en el día 1, revisión de permisos con negocio, prueba de carga temprana y límites/almacenamiento de objetos con lifecycle.
