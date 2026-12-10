-- =====================================================================
-- Parte C: CREACION DE INDICES
-- =====================================================================


-- ---------------------------------------------------------------------
-- 0) para hacer este ejemplo se ejecuta una funcion para agregar mas ticket ya que para notar diferencia en los planes de ejecucion
--    es necesario un volumen mayor de datos el cual nos aumentara de 200 registros a 100000 y lo mismo para los comentarios
-- ---------------------------------------------------------------------
INSERT INTO TICKETS (TITLE, DESCRIPTION, PRIORITY_ID, STATUS_ID, CREATED_AT, UPDATED_AT, CREATED_BY)
SELECT 'Ticket masivo ' || LEVEL,
       'Descripción de prueba masiva número ' || LEVEL,
       MOD(LEVEL, 4) + 1,
       CASE WHEN MOD(LEVEL, 10) < 6 THEN 4      -- Closed
            WHEN MOD(LEVEL, 10) < 8 THEN 3      -- Resolved
            WHEN MOD(LEVEL, 10) = 8 THEN 2      -- InProgress
            ELSE 1 END,                         -- Open
       SYSTIMESTAMP - NUMTODSINTERVAL(MOD(LEVEL * 7919, 525600), 'MINUTE'),
       SYSTIMESTAMP - NUMTODSINTERVAL(MOD(LEVEL * 7919, 525600), 'MINUTE'),
       (SELECT MIN(USER_ID) FROM USERS) + MOD(LEVEL, 5)
  FROM DUAL
CONNECT BY LEVEL <= 100000;

INSERT INTO TICKET_COMMENTS (TICKET_ID, TEXT, CREATED_AT, CREATED_BY)
SELECT t.TICKET_ID, 'Comentario masivo de prueba', t.CREATED_AT + INTERVAL '1' HOUR, t.CREATED_BY
  FROM TICKETS t
 WHERE t.TITLE LIKE 'Ticket masivo%';

COMMIT;

-- Estadísticas actualizadas: el optimizador decide según ellas
BEGIN
    DBMS_STATS.GATHER_TABLE_STATS(USER, 'TICKETS');
    DBMS_STATS.GATHER_TABLE_STATS(USER, 'TICKET_COMMENTS');
END;
/


-- ---------------------------------------------------------------------
-- 1) PLAN ANTES de los índices (consulta 1 del listado, con valores literales)
--    Anota: operaciones (TABLE ACCESS FULL?) y la columna Cost.
-- ---------------------------------------------------------------------

SELECT p.TICKET_ID, p.TITLE, tp.TP_DESCRIPTION, ts.TS_DESCRIPTION, p.CREATED_AT,
       u.DISPLAY_NAME,
       (SELECT COUNT(*) FROM TICKET_COMMENTS c WHERE c.TICKET_ID = p.TICKET_ID) AS COMMENT_COUNT
  FROM (SELECT TICKET_ID, TITLE, PRIORITY_ID, STATUS_ID, CREATED_AT, CREATED_BY
          FROM TICKETS
         WHERE STATUS_ID = 1 AND PRIORITY_ID = 2
         ORDER BY CREATED_AT DESC, TICKET_ID DESC
        OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY) p
  JOIN USERS             u  ON u.USER_ID = p.CREATED_BY
  JOIN TICKET_PRIORITIES tp ON tp.TP_ID  = p.PRIORITY_ID
  JOIN TICKET_STATUSES   ts ON ts.TS_ID  = p.STATUS_ID
 ORDER BY p.CREATED_AT DESC, p.TICKET_ID DESC;

-- ---------------------------------------------------------------------
-- 2) LOS DOS ÍNDICES PROPUESTOS
-- ---------------------------------------------------------------------

-- 0) ya que nosotros separamos el status y prioridad en tablas propias esto genera un indice por la PK y restriccion UNIQUE
--    por lo que ya no aporta al ejercicio

-- Índice 1: filtro del listado (estado + prioridad) y orden por fecha.
-- buscando por los indices y buscando despues por fecha
-- puede ir directo a las filas del filtro ya ordenadas por fecha.
CREATE INDEX IX_TICKETS_STATUS_PRIORITY_DATE
    ON TICKETS (STATUS_ID, PRIORITY_ID, CREATED_AT, TICKET_ID);
-- Índice 2: clave foránea de los comentarios.
-- Oracle NO indexa las FK solas. Sin este índice, cada conteo de comentarios
-- por ticket y cada GET /tickets/{id}/comments recorre toda la tabla.
CREATE INDEX IX_COMMENTS_TICKET_ID
    ON TICKET_COMMENTS (TICKET_ID);


-- ---------------------------------------------------------------------
-- 3) PLAN DESPUÉS: repite exactamente la misma consulta y compara
--    Busca: INDEX RANGE SCAN en lugar de TABLE ACCESS FULL, y un Cost menor.
-- ---------------------------------------------------------------------
SELECT p.TICKET_ID, p.TITLE, tp.TP_DESCRIPTION, ts.TS_DESCRIPTION, p.CREATED_AT,
       u.DISPLAY_NAME,
       (SELECT COUNT(*) FROM TICKET_COMMENTS c WHERE c.TICKET_ID = p.TICKET_ID) AS COMMENT_COUNT
  FROM (SELECT TICKET_ID, TITLE, PRIORITY_ID, STATUS_ID, CREATED_AT, CREATED_BY
          FROM TICKETS
         WHERE STATUS_ID = 1 AND PRIORITY_ID = 2
         ORDER BY CREATED_AT DESC, TICKET_ID DESC
        OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY) p
  JOIN USERS             u  ON u.USER_ID = p.CREATED_BY
  JOIN TICKET_PRIORITIES tp ON tp.TP_ID  = p.PRIORITY_ID
  JOIN TICKET_STATUSES   ts ON ts.TS_ID  = p.STATUS_ID
 ORDER BY p.CREATED_AT DESC, p.TICKET_ID DESC;


-- ---------------------------------------------------------------------
-- 4) ANTIPATRÓN A MOSTRAR: búsqueda con función sobre la columna y comodín inicial
--    (consulta 3). Revisa su plan: seguirá en TABLE ACCESS FULL aunque indexes TITLE.
-- ---------------------------------------------------------------------

SELECT TICKET_ID, TITLE
  FROM TICKETS
 WHERE UPPER(TITLE) LIKE '%FACTURACIÓN%' OR UPPER(DESCRIPTION) LIKE '%FACTURACIÓN%';


-- Para repetir la prueba desde cero:
-- DROP INDEX IX_TICKETS_STATUS_PRIORITY_DATE;
-- DROP INDEX IX_COMMENTS_TICKET_ID;
-- DELETE FROM TICKETS WHERE TITLE LIKE 'Ticket masivo%';   -- los comentarios caen por CASCADE
-- COMMIT;



