# Helpdesk: prueba técnica Fullstack (.NET / Angular / Oracle)

Sistema de tickets de soporte: API REST en .NET 8, frontend en Angular 22 y base de datos Oracle.

## Contenido del repositorio

| Carpeta | Qué hay |
|---|---|
| `backend/` | API .NET 8 en capas (Domain, Application, Infrastructure, Api) y pruebas xUnit |
| `frontend/` | Aplicación Angular (listado con filtros, creación, detalle, comentarios y edición) |
| `db/` | Scripts Oracle: DDL, datos de prueba, consultas, índices y planes de ejecución |
| `docs/` | Decisiones del backend y del frontend, y análisis del caso |

## Requisitos

- .NET SDK 8 (el repo fija la versión en `backend/global.json`)
- Node.js 22 y npm
- Docker (para Oracle Database Free)

## Cómo levantarlo

### 1. Base de datos

```powershell
docker run -d --name oracle-free -p 1521:1521 `
  -e ORACLE_PASSWORD=<clave-admin> `
  -e APP_USER=helpdesk -e APP_USER_PASSWORD=Helpdesk123 `
  gvenzl/oracle-free:slim
```

Cuando el contenedor esté listo, ejecuta en orden los scripts de `db/` contra el servicio `FREEPDB1` con el usuario `helpdesk`:

1. ⚠️ VERIFICA nombres: `01_schema.sql` (tablas, claves, índices)
2. ⚠️ VERIFICA nombres: `02_seed.sql` (5 usuarios, 200 tickets, 334 comentarios)

### 2. Backend

```powershell
cd backend
dotnet run --project src/Helpdesk.Api --launch-profile http
```

La API queda en http://localhost:5030 y Swagger en http://localhost:5030/swagger.

La cadena de conexión y la clave JWT están en `backend/src/Helpdesk.Api/appsettings.json`. **Son valores de desarrollo**; en producción deben venir de variables de entorno o de un gestor de secretos.

### 3. Frontend

```powershell
cd frontend
npm install
npx ng serve
```

Abre http://localhost:4200.

### Usuario de prueba

`felipe.maldonado@empresa.cl` / `Demo123!` (solo desarrollo; hay 5 usuarios sembrados con la misma clave).

## Pruebas

```powershell
cd backend
dotnet test
```

33 pruebas unitarias (dominio y servicios).

## API

Todos los endpoints requieren `Authorization: Bearer <token>`, salvo el login.

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/auth/login` | Devuelve el token JWT |
| GET | `/api/tickets` | Listado paginado con filtros, búsqueda y orden |
| GET | `/api/tickets/{id}` | Detalle, con `allowedNextStatuses` |
| POST | `/api/tickets` | Crea un ticket (201) |
| PUT | `/api/tickets/{id}` | Edita título, descripción y prioridad |
| PATCH | `/api/tickets/{id}/status` | Cambia el estado, un paso a la vez |
| GET | `/api/tickets/{ticketId}/comments` | Lista los comentarios |
| POST | `/api/tickets/{ticketId}/comments` | Agrega un comentario |

La documentación completa, con parámetros y códigos de respuesta, está en Swagger.

### Ejemplo

```bash
# 1. Login
curl -X POST http://localhost:5030/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"felipe.maldonado@emp