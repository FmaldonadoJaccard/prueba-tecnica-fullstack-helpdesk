# Decisiones del backend

API REST de tickets de soporte en .NET 8, con Oracle como base de datos.

## Arquitectura

Capas con dependencias hacia adentro:

- **Domain:** entidades (`Ticket`, `Comment`, `User`), enums y reglas de negocio. No depende de nada.
- **Application:** casos de uso (servicios), DTOs, validadores (FluentValidation) y abstracciones (repositorios, `IUnitOfWork`, `ICurrentUser`, `ITokenService`).
- **Infrastructure:** EF Core con Oracle, repositorios, hash de contraseñas (bcrypt) y generación de JWT.
- **Api:** controladores, middleware de errores, autenticación, CORS y Swagger.

Las reglas viven en el dominio y en la capa de aplicación, no en los controladores. Los controladores solo traducen HTTP a llamadas de servicio.

## Reglas de negocio

- **Flujo de estados:** Open ↔ InProgress ↔ Resolved → Closed. Solo se avanza o retrocede un paso; saltar estados está prohibido. **Closed es final**: un ticket cerrado no se edita ni cambia de estado.
- La API calcula `allowedNextStatuses` y el front solo dibuja esos botones, así la regla no se duplica.
- **Comentarios en tickets cerrados: permitidos.** Un cierre no debería impedir dejar una nota posterior (por ejemplo, una reapertura solicitada). Si el negocio quisiera lo contrario, el cambio es una línea en `CommentService`.

## Validación y errores

- Los validadores de FluentValidation son la fuente de verdad (título 5-120, descripción 10-2000, comentario 2-1000, consulta con página ≥ 1, tamaño 1-100 y orden en lista blanca). El front replica las reglas solo por experiencia de usuario.
- Un middleware global convierte excepciones en `ProblemDetails`:

| Excepción | Código |
|---|---|
| `ValidationException` | 400 (con diccionario `errors` por campo) |
| `UnauthorizedException` | 401 |
| `NotFoundException` | 404 |
| `DomainException` (incluye transición inválida) | 409 |
| Cualquier otra | 500 con mensaje genérico y `traceId` |

El 500 nunca expone detalles internos; el detalle queda en el log, correlacionado por `traceId`.

## Seguridad

- **JWT HS256** con claims `sub`, `email`, `name` y `jti`, y expiración configurable. La clave se valida al arrancar (mínimo 32 caracteres) y la API no inicia si falta.
- Contraseñas con **bcrypt**.
- `MapInboundClaims = false` para leer los claims con su nombre original. El usuario actual se obtiene del claim `sub` mediante `ICurrentUser`.
- Todos los endpoints requieren autenticación salvo `POST /api/auth/login`.
- **CORS** restringido a los orígenes de `Cors:AllowedOrigins`.
- El login responde con el mismo mensaje para usuario inexistente y contraseña incorrecta, para no revelar qué correos existen.
- Orden por lista blanca en la consulta: el cliente nunca envía nombres de columna a SQL.
- EF Core usa consultas parametrizadas, lo que previene inyección SQL.

## Datos

- El esquema se crea con scripts SQL (`/db`), **sin migraciones de EF**. se toma esta desicion para crear contexto de BD existe desde antes de la creacion del proyecto
- Las fechas se guardan en UTC y se obtienen mediante `TimeProvider`, lo que permite probar la lógica con un reloj controlado.
- El mapeo entre entidades y DTOs es manual, para no sumar una dependencia por pocas clases.

## Observabilidad

Logging estructurado con `ILogger` y plantillas de mensaje con parámetros. Los errores inesperados se registran con su excepción y `traceId`.

## Pruebas

33 pruebas unitarias con xUnit: reglas del dominio y servicios (con NSubstitute y `FakeTimeProvider`). No cubren Oracle ni el pipeline HTTP.

## Limitaciones conocidas

- **Sin HTTPS configurado** en desarrollo; en producción debe terminarse TLS en el proxy o en Kestrel.
- **Secretos:** la clave JWT y la cadena de conexión de `appsettings.json` son de desarrollo. En producción deben venir de variables de entorno.
- **Sin bloqueo de cuentas ni limitación de tasa** en el login (fuerza bruta).
- **Sin control de concurrencia** gana el último en guardar. Se resolvería con una columna de versión.
- **Sin pruebas de integración:** una prueba con `WebApplicationFactory<Program>` habría detectado a tiempo un controlador faltante. Es el siguiente paso natural.
- **Catálogos** (estados y prioridades) como enums en código; un `GET /api/catalogs` los expondría al front. esto nos permitiria tener un catalogo dinamico para los estados y prioridades, lo que el dia de mañana nos genera la posibilidad de manejar estados y prioridades desde produccion y asi controlar las reglas desde BD sin tener que generar nuevas versiones