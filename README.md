# Examen Técnico Fullstack (.NET / Front-End) — Helpdesk de Tickets

Sistema de **Tickets de Soporte** (helpdesk): API REST en .NET, front-end web y base de datos Oracle.

## Estructura del repositorio

| Carpeta | Contenido | Estado |
|---|---|---|
| `/db` | Scripts SQL (esquema, datos de prueba, consultas, índices) y respuestas de la Parte C | Completo |
| `/backend` | API REST en .NET 8, arquitectura en capas | Pendiente |
| `/frontend` | Aplicación Angular o React | Pendiente |
| `/docs` | Decisiones técnicas, caso de análisis, capturas | En curso |

## Requisitos

- Docker Desktop (para Oracle Database Free)
- .NET SDK 8 *(el enunciado menciona .NET 8 y .NET 6 en distintas secciones; se usa 8)*
- Node.js LTS *(para el front-end)*

## Base de datos (Oracle Database Free)

1. Levantar Oracle en Docker:

```powershell
docker run -d --name oracle-free -p 1521:1521 -e ORACLE_PASSWORD=Admin123 -e APP_USER=helpdesk -e APP_USER_PASSWORD=Helpdesk123 -v oracle-data:/opt/oracle/oradata gvenzl/oracle-free:slim
docker logs -f oracle-free   # esperar "DATABASE IS READY TO USE!"
```

2. Conexión: `localhost:1521/FREEPDB1`, usuario `helpdesk`, contraseña `Helpdesk123`.

3. Ejecutar los scripts de `/db` en orden:

| Script | Contenido |
|---|---|
| `01_schema.sql` | Tablas, claves y catálogos (prioridades y estados) |
| `02_seed.sql` | 5 usuarios, 200 tickets y comentarios de prueba |
| `03_queries.sql` | Parte B: consultas con JOIN, GROUP BY y paginación |
| `04_indexes.sql` | Parte C: índices, planes de ejecución y antipatrón |

Respuestas escritas de performance: `db/respuestas_parte_c.md`.

### Usuarios de prueba

Todos con contraseña `Demo123!` (solo desarrollo; en la base se guarda únicamente el hash bcrypt):

`felipe.maldonado@empresa.cl`, `fabian.quinteros@empresa.cl`, `eduardo.pohl@empresa.cl`, `diego.galvez@empresa.cl`, `catalina.monsalve@empresa.cl`

## Decisiones de modelado

- Nombres de tablas y columnas en inglés; descripciones de los catálogos en español (`TP_DESCRIPTION`, `TS_DESCRIPTION`).
- Prioridad y estado como número con tabla de parámetros y clave foránea (se pueden agregar valores sin cambiar el esquema).
- Las reglas de validación (largos, formatos) viven en la capa de aplicación, no como `CHECK` en la base de datos.

## Backend y Frontend

Pendientes de documentar (comandos de ejecución, endpoints y ejemplos de requests).
