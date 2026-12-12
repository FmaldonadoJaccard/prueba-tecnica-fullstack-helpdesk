# Caso de Análisis — Módulo de Gestión de Incidencias

Empresa de logística · Integración con portal legado Java (solo lectura)

---

## A) Requerimientos

### Requerimientos funcionales

| ID | Requerimiento |
|---|---|
| RF1 | **Crear incidencia:** el operador crea una incidencia asociada a una entrega fallida (n° de entrega, tipo, descripción, prioridad). El área de la incidencia es por defecto el área de quien la crea. |
| RF2 | **Gestionar incidencia:** el supervisor cambia el estado, asigna un responsable (solo usuarios del área de la incidencia) y puede derivarla a otra área. Al derivar, el responsable se limpia o se valida contra la nueva área. |
| RF3 | **Historial de cambios (auditoría):** cada cambio registra quién, qué, cuándo, valor anterior y valor nuevo. |
| RF4 | **Consultar y filtrar + dashboard:** consulta paginada por estado, prioridad, fecha, área y responsable. Dashboard por área con incidencias por estado, tiempo promedio de resolución, antigüedad de las abiertas y tipos de falla más frecuentes. |
| RF5 | **Consultar entregas en el portal legado:** los datos de la entrega se obtienen del sistema legado en modo solo lectura. |
| RF6 | **Roles por área con reemplazos temporales:** los roles (Operador, Supervisor, Administrador) se asignan por área y con vigencia (`ValidFrom` / `ValidTo`), lo que permite cubrir reemplazos sin crear usuarios nuevos. El Supervisor incluye los permisos del Operador. |

### Requerimientos no funcionales

| ID | Requerimiento |
|---|---|
| RNF1 | **Seguridad (secure-by-default):** autenticación JWT, autorización por rol **y área**, validación de inputs en backend, HTTPS obligatorio y rate limiting para terceros. |
| RNF2 | **Rendimiento:** soportar picos de 10.000 incidencias/día, con un tiempo de respuesta p95 menor a 500 ms en consultas paginadas. |
| RNF3 | **Integración y resiliencia:** API versionada (`/api/v1`) y documentada con OpenAPI. Si el legado se cae, la creación de incidencias sigue operando (timeout, reintentos, circuit breaker). |
| RNF4 | **Observabilidad y auditoría:** logs estructurados con correlation id, métricas y trazas (OpenTelemetry). El historial es inmutable: solo se insertan registros. |

### Supuestos

| ID | Supuesto |
|---|---|
| S1 | Existe un proveedor de identidad corporativo que emite los JWT. El módulo no maneja contraseñas. |
| S2 | Del legado tenemos acceso de solo lectura, y cada entrega tiene un código único. |
| S3 | Una entrega puede tener varias incidencias, y cada incidencia corresponde a una sola entrega. |
| S4 | Los terceros son sistemas (no personas) y se autentican con *client credentials*. |
| S5 | El legado sigue en producción, así que existe un equipo de soporte (interno o externo) al que podemos recurrir. |
| S6 | Ver incidencias de otras áreas es un permiso del supervisor, solo de lectura. |

### Preguntas abiertas

| ID | Pregunta |
|---|---|
| P1 | ¿Qué expone el legado (API REST/SOAP, BD directa o archivos)? Se confirma con su equipo de soporte. Si no hay documentación, interpretamos su estructura analizando el esquema de BD y el código. |
| P2 | ¿Cuánto tiempo se conservan las incidencias cerradas y su auditoría? ¿Después de ese plazo se archivan o se eliminan? ¿Hay alguna norma que lo exija? |
| P3 | ¿Qué pueden hacer los terceros: solo consultar o también crear incidencias? |
| P4 | ¿Hay un SLA por prioridad (por ejemplo, una Crítica resuelta en 2 horas)? |
| P5 | ¿Cuáles son los estados y sus reglas de transición (quién puede pasar de un estado a otro, si se puede reabrir, si algún cambio exige comentario, si el flujo varía por área)? ¿Deben poder configurarse sin hacer un nuevo despliegue? |
| P6 | ¿Hay que notificar al responsable cuando se le asigna una incidencia (correo o push)? |
| P7 | ¿Cuánta disponibilidad tiene el equipo de soporte del legado? ¿Pueden participar en el proyecto o solo responder consultas puntuales? |
| P8 | ¿El legado publica eventos (por ejemplo "entrega fallida") que permitan crear incidencias automáticamente? |
| P9 | ¿Qué errores conocidos o limitaciones tiene el legado (datos inconsistentes, caídas frecuentes, ventanas de mantenimiento)? |
| P10 | ¿Por qué se construye un módulo nuevo en vez de extender el legado? ¿Hay un plan para reemplazarlo? |
| P11 | ¿Las áreas y los usuarios ya existen en algún sistema (legado, RRHH o el proveedor de identidad) que debamos reutilizar? |

---

## B) Propuesta técnica

### Arquitectura en alto nivel

```
[Front Angular]      [Terceros]
        \               /
         [API Gateway]  ← autenticación, rate limit, versionado
               |
   [API .NET 8 - Monolito modular]
   ├─ Incidencias
   ├─ Áreas y Accesos (roles por área)
   ├─ Auditoría
   ├─ Reportes (dashboard)
   └─ Integración Legado (adaptador)
         |                    |
     [Oracle]        [Portal legado Java]
                      (solo lectura)
         |
   [Proveedor de identidad] → emite los JWT
```

- **Monolito modular:** 10.000 incidencias/día son ~0,12 por segundo en promedio, y ~1–2 por segundo en un pico de 10 veces el promedio. Ese volumen no justifica microservicios. Además, la auditoría necesita transacciones locales, y el monolito escala horizontalmente con varias instancias detrás de un balanceador.
- **API Gateway** como punto único de entrada, tanto para el front como para los terceros.
- **Adaptador del legado (anti-corruption layer):** aísla la integración, así que un cambio en lo que expone el legado solo afecta a ese módulo.

### Capas y módulos

**Backend .NET 8:** las capas son proyectos y los módulos son carpetas.

```
Incidents.Api            → Controllers, middleware de errores, políticas de autorización
Incidents.Application    → Casos de uso por módulo
   ├─ Incidents/
   ├─ Access/
   ├─ Audit/
   ├─ Reports/
   └─ Legacy/            (interfaz IDeliveryProvider)
Incidents.Domain         → Entidades y reglas
Incidents.Infrastructure → EF Core/Oracle, Dapper, implementación del adaptador
Incidents.Tests
```

Regla del monolito modular: **un módulo no accede a las tablas de otro**. La comunicación entre módulos es por interfaces.

**Front Angular (standalone components):**

```
core/      → interceptores (JWT, errores, correlation id), guards por rol
shared/    → tabla, filtros, badges de estado, spinner
features/
   ├─ incidents/   (listado, detalle, crear, historial)
   ├─ dashboard/
   └─ admin/       (áreas, asignación de roles)
```

Los guards del front solo ocultan pantallas. **La autorización y la validación reales ocurren en la API**, porque los terceros la consumen directamente.

### Persistencia y auditoría

- **Esquema propio en Oracle.** No se escribe ni se depende de las tablas del legado.
- Tablas principales: `Incident`, `Area`, `User`, `Role`, `UserAreaRole`, `IncidentHistory`. Los estados y transiciones (`Status`, `StatusTransition`) quedan sujetos a la P5.
- `User` no guarda contraseñas. Se registra automáticamente en el primer ingreso con los datos del JWT y queda sin permisos hasta que un administrador le asigna área y rol.
- **Concurrencia optimista** con una columna de versión en `Incident`: dos ediciones simultáneas producen un `409 Conflict` en vez de que una pise a la otra.
- **No hay `DELETE` desde la API.** Una incidencia creada por error se anula mediante un estado.
- **EF Core** para la escritura y **Dapper** para el dashboard y el legado (ver ADR 1).
- El dashboard lee de una **vista materializada** que se refresca periódicamente, para no competir con la operación transaccional.

**Auditoría:**

```
IncidentHistory (Id, IncidentId, Field, OldValue, NewValue,
                 ChangedBy, ChangedAt, CorrelationId)
```

- Se registra automáticamente con un interceptor de EF Core (ver ADR 2).
- Se graba en la **misma transacción** que el cambio: si falla la auditoría, el cambio no ocurre.
- **Inmutable a nivel de BD:** el usuario de la aplicación solo tiene `INSERT` y `SELECT` sobre la tabla.
- `CorrelationId` conecta cada registro con los logs de la request.
- **Volumen y retención:** ~50.000 filas/día (~18 millones/año). `Incident` e `IncidentHistory` se **particionan por mes**. Un job programado (Oracle Scheduler) archiva o purga particiones completas según la política que defina la P2, sin `DELETE` masivos.

### Integración con el sistema legado

La aplicación depende solo de la interfaz `IDeliveryProvider`. La implementación depende de la respuesta a la P1, en este orden de preferencia:

1. **API del legado (REST/SOAP).**
2. **Vistas o consultas de solo lectura** en un **esquema propio de integración** (`INTEG_LEGACY`) con `GRANT SELECT` sobre sus tablas, consultadas con Dapper. No se crean objetos en el esquema del legado.
3. **Batch o archivos**, como última opción.

- El acceso es **interno**: no se expone por el API Gateway, para no publicar datos del legado saltándose sus reglas y su seguridad.
- Al leer las tablas hay que **interpretar las reglas que viven en el código Java** (estados calculados, borrados lógicos). Para eso son importantes la P9 y el equipo de soporte.
- **Snapshot:** al crear la incidencia se guardan los datos clave de la entrega (código, cliente, dirección, fecha). La incidencia se puede leer aunque el legado esté caído, y queda la foto de la entrega al momento de la falla.
- **Resiliencia:** timeout, reintentos y circuit breaker con Polly. Si el legado no responde, la incidencia se crea *pendiente de validación* y un proceso en segundo plano la completa después. Las entregas consultadas se guardan en caché con una expiración corta.
- **Colas:** solo si el legado publica eventos (P8).
- **Vida útil:** si el legado se va a reemplazar (P10), este módulo es la primera pieza de una migración gradual (*strangler fig*) y el adaptador es temporal.

### Manejo de errores y observabilidad

**Errores:** un middleware global devuelve respuestas **ProblemDetails (RFC 9457)**:

| Código | Caso |
|---|---|
| 400 | Validación |
| 401 | No autenticado |
| 403 | Sin permiso (por ejemplo, un supervisor de otra área) |
| 404 | No encontrado |
| 409 | Transición inválida o conflicto de concurrencia |
| 503 | Legado no disponible |
| 500 | Error inesperado |

Cada error incluye un `traceId`. En producción nunca se expone el stack trace.

**Observabilidad:**
- **Logs:** Serilog estructurado, con `CorrelationId`. Nunca se registran tokens ni datos personales.
- **Métricas técnicas:** latencia p95, tasa de errores, estado del circuit breaker, latencia del legado.
- **Métricas de negocio:** incidencias por minuto y por área, e incidencias *pendientes de validación* (alerta temprana de fallas del legado).
- **Trazas:** OpenTelemetry, de punta a punta (gateway → API → Oracle → legado).
- **Health checks:** `/health` revisa Oracle y el legado.

---

## C) Decisiones de arquitectura (ADR)

### ADR 1: EF Core vs Dapper

**Contexto:** El módulo escribe en un esquema propio con auditoría obligatoria. También lee reportes de alto volumen y datos del legado, cuyo esquema no controlamos.
**Decisión:** EF Core para la escritura en nuestro esquema y Dapper para el dashboard y las consultas al legado.
**Consecuencias:**
- (+) EF da migraciones y un interceptor que audita cada cambio automáticamente.
- (+) Dapper permite SQL optimizado y leer el legado sin mapear su esquema.
- (−) El equipo debe manejar dos herramientas de acceso a datos.

### ADR 2: Auditoría en aplicación vs triggers

**Contexto:** Cada cambio de una incidencia debe quedar registrado con quién, qué y cuándo.
**Decisión:** Auditar en la aplicación (interceptor de EF Core), en la misma transacción que el cambio, con una tabla de historial solo de inserción.
**Alternativa descartada:** Triggers en Oracle. Si un update omite `UpdatedBy`, el trigger audita al usuario equivocado sin dar error.
**Consecuencias:**
- (+) Las reglas quedan en una sola capa, testeables y versionadas.
- (−) Los cambios hechos fuera de la API no quedan auditados (mitigable a futuro con un trigger de respaldo).

---

## D) Enfoque ágil — Sprint 1 (2 semanas)

**Objetivo del sprint:** que un operador pueda registrar una incidencia y un supervisor gestionarla, con auditoría y seguridad desde el día 1.

### User stories

**Épica: Gestión de Incidencias**

| HU | Historia | Pts |
|---|---|---|
| HU1 | Como **operador** quiero crear una incidencia asociada a una entrega fallida para que el problema quede registrado y se gestione | 5 |
| HU2 | Como **operador** quiero ver por defecto las incidencias de mi área, y como **supervisor** ampliar la vista a otras áreas, para enfocarme en lo mío sin perder visibilidad | 5 |
| HU3 | Como **supervisor** quiero asignar un responsable de mi área para que cada incidencia tenga dueño | 3 |
| HU4 | Como **supervisor** quiero cambiar el estado de una incidencia para reflejar su avance | 5 |
| HU5 | Como **supervisor** quiero derivar una incidencia a otra área para que la resuelva quien corresponde | 3 |

**Épica: Auditoría y Seguridad**

| HU | Historia | Pts |
|---|---|---|
| HU6 | Como **supervisor** quiero ver el historial de cambios de una incidencia para saber quién hizo qué y cuándo | 5 |
| HU7 | Como **administrador** quiero asignar roles por área con fecha de vigencia para cubrir reemplazos temporales | 5 |
| HU9 | Como **trabajador** quiero que mi cuenta se registre automáticamente al ingresar con mis credenciales corporativas para no depender de que alguien me cree el usuario | 3 |

**Épica: Integración Legado**

| HU | Historia | Pts |
|---|---|---|
| HU8 | Como **operador** quiero que los datos de la entrega se carguen desde el portal legado para no tener que digitarlos | 8 |

**Total: 42 puntos** (Fibonacci). Supuesto: equipo de ~4 personas, con la velocidad aún por confirmar.

- La HU4 queda condicionada a la P5. Si no hay respuesta, se implementa solo el flujo base.
- El dashboard queda para el sprint 2, cuando haya datos acumulados.

### Criterios de aceptación

**HU1: Crear incidencia**
1. **Dado** un operador autenticado, **cuando** crea una incidencia con un código de entrega válido, tipo, descripción y prioridad, **entonces** se crea en estado *Abierta*, con el área del operador y los datos de la entrega copiados desde el legado.
2. **Dado** que faltan campos obligatorios o no cumplen el largo, **cuando** envía el formulario, **entonces** recibe un `400` con el detalle de cada campo.
3. **Dado** que el código de entrega no existe en el legado, **cuando** crea la incidencia, **entonces** recibe un `400` con el mensaje "Entrega no encontrada".
4. **Dado** que el legado no responde, **cuando** crea la incidencia, **entonces** se crea igual, marcada como *pendiente de validación*.
5. **Dado** que la incidencia se creó, **entonces** queda un registro en el historial con el usuario y la fecha.

**HU3: Asignar responsable**
1. **Dado** un supervisor del área de la incidencia, **cuando** asigna a un usuario de esa misma área, **entonces** queda asignado y se registra en el historial el responsable anterior y el nuevo.
2. **Dado** un supervisor, **cuando** abre el selector de responsables, **entonces** solo ve usuarios con rol vigente en el área de la incidencia.
3. **Dado** un usuario de otra área, **cuando** se intenta asignarlo, **entonces** se recibe un `400` (se valida también en el backend, no solo en el selector).
4. **Dado** un supervisor de *otra* área o un operador, **cuando** intenta asignar, **entonces** recibe un `403`.
5. **Dado** un supervisor cuyo rol temporal ya venció, **cuando** intenta asignar, **entonces** recibe un `403`.

### Riesgos

| # | Riesgo | Impacto | Mitigación |
|---|---|---|---|
| R1 | No sabemos qué expone el legado (P1, P9) | La HU8 puede crecer o bloquearse | Investigación técnica acotada (máximo 2 días) al inicio del sprint. El adaptador aísla el cambio y, si el legado falla, la incidencia se crea "pendiente de validación" |
| R2 | Las reglas de estado no están definidas (P5) | La HU4 queda bloqueada o se rehace | Resolver la P5 en el refinamiento previo. Si no hay respuesta, se implementa solo el flujo base |
| R3 | Poca disponibilidad del soporte del legado (P7), que prioriza sus emergencias | Retrasa la integración | Canal de consultas asíncrono (foro, Teams o tickets), con un tiempo de respuesta acordado con su jefatura y registrado por escrito. El Scrum Master hace seguimiento y escala con el PO si una consulta bloquea el sprint. Plan B: la investigación técnica acotada analiza el esquema y el código sin depender de ellos |
| R4 | No conocemos la velocidad real del equipo | Los 42 pts pueden no alcanzar | Priorizar con el PO. Si hay que recortar, primero salen la HU5 y la HU7 (roles precargados temporalmente). La HU8 se mantiene, porque sin entregas no hay incidencias |
| R5 | Demoras en el acceso al proveedor de identidad corporativo | Bloquea el login y la HU9 | Desarrollar con un JWT simulado en local y conectar el real cuando esté el acceso |
