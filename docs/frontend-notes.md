# Notas de frontend

la aplicacion corre en Angular 22

## Cómo ejecutarlo

cd frontend
npm install
npx ng serve


## comunicacion

para la comunicacion, la API debe estar corriendo en http://localhost:5030 (se configura en `src/environments/environment.development.ts`). se mantiene En al archivo enviroment original que apunta a producción se usa `/api` (`environment.ts`), pensado para servir el front detrás del mismo dominio o de un proxy.

## Estructura de carpetas

- `core/models`: se generan las clases que albergan los objetos y se diferencian entre los request y response en el mismo archivo
                 para simplificar el diseño.
- `core/auth`  : se dejan los archivos guard interceptor y el service que manejan tanto la autentificacion, la sesion y el service 
                 del login
- `core/tickets`: servicios HTTP de tickets y comentarios.
- `features`: una carpeta por pantalla que definen los componentes usados (login, listado, formulario, detalle, comentarios).
- `core/http`, `core/validation`: funciones del sistema (mensajes de error, errores del servidor en formularios, validador de texto con trim).

## mejoras Futuras

- **Estilos duplicados:** `.card`, `.btn`, `.alert` y `.badge` están repetidos en varios `.scss` de componentes. Se prefirió no tocarlos para no arriesgar regresiones visuales; lo correcto es moverlos a `styles.scss`.
- **Etiquetas de estado y prioridad fijas** en el front (`STATUS_LABELS`, `PRIORITY_LABELS`). Si se agrega el endpoint `GET /api/catalogs`, deberían cargarse desde ahí, se deja como pendiente ya que podemos manejar el caso de aumentar o modificar el catalogo de estados y prioridades para un formulario mas dinamico.
- **Cambios sin guardar:** no hay aviso al salir del formulario con datos modificados.
- **Comentarios:** al agregar uno se añade a la lista local sin recargar, así que no aparecen los comentarios de otras personas hasta refrescar.

