

-- Los parámetros van como variables bind (:nombre).
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) 1. **Listado paginado** de tickets por `Status` y `Priority`, incluyendo:
--   - total de comentarios por ticket
--   - nombre del creador
--    Valores de prueba: :status_id = 1, :priority_id = 2,
--                       :page_offset = 0, :page_size = 10
-- ---------------------------------------------------------------------
SELECT t.TICKET_ID,
       t.TITLE,
       tp.TP_DESCRIPTION  AS PRIORITY_NAME,
       ts.TS_DESCRIPTION  AS STATUS_NAME,
       t.CREATED_AT,
       u.DISPLAY_NAME     AS CREATED_BY_NAME,
       COUNT(c.COMMENT_ID) AS COMMENT_COUNT
  FROM TICKETS t
  JOIN USERS             u  ON u.USER_ID = t.CREATED_BY
  JOIN TICKET_PRIORITIES tp ON tp.TP_ID  = t.PRIORITY_ID
  JOIN TICKET_STATUSES   ts ON ts.TS_ID  = t.STATUS_ID
  LEFT JOIN TICKET_COMMENTS c ON c.TICKET_ID = t.TICKET_ID   -- LEFT: incluye tickets sin comentarios
 WHERE t.STATUS_ID   = :status_id
   AND t.PRIORITY_ID = :priority_id
 GROUP BY t.TICKET_ID, t.TITLE, tp.TP_DESCRIPTION, ts.TS_DESCRIPTION,
          t.CREATED_AT, u.DISPLAY_NAME
 ORDER BY t.CREATED_AT DESC, t.TICKET_ID DESC                 -- TICKET_ID desempata: paginación estable
OFFSET :page_offset ROWS FETCH NEXT :page_size ROWS ONLY;

-- 1b) Total de filas del mismo filtro (para calcular el número de páginas)
SELECT COUNT(*) AS TOTAL_ROWS
  FROM TICKETS t
 WHERE t.STATUS_ID   = :status_id
   AND t.PRIORITY_ID = :priority_id;


-- ---------------------------------------------------------------------
-- 2. **Top 5** usuarios que más tickets crearon en el último mes
-- ---------------------------------------------------------------------
SELECT u.USER_ID,
       u.DISPLAY_NAME,
       COUNT(*) AS TICKET_COUNT
  FROM USERS u
  JOIN TICKETS t ON t.CREATED_BY = u.USER_ID
 WHERE t.CREATED_AT >= ADD_MONTHS(SYSDATE, -1)    
 GROUP BY u.USER_ID, u.DISPLAY_NAME
 ORDER BY TICKET_COUNT DESC, u.DISPLAY_NAME       -- el nombre desempata
FETCH FIRST 5 ROWS ONLY;  --se deja la cantidad solicitada


-- ---------------------------------------------------------------------
-- 3) Buscar tickets donde `q` aparezca en Title o Description (case-insensitive si aplica)
--    Valores de prueba: :q = 'facturación', :page_offset = 0, :page_size = 10
-- ---------------------------------------------------------------------
SELECT t.TICKET_ID,
       t.TITLE,
       ts.TS_DESCRIPTION AS STATUS_NAME,
       tp.TP_DESCRIPTION AS PRIORITY_NAME,
       u.DISPLAY_NAME    AS CREATED_BY_NAME,
       t.CREATED_AT
  FROM TICKETS t
  JOIN USERS             u  ON u.USER_ID = t.CREATED_BY
  JOIN TICKET_PRIORITIES tp ON tp.TP_ID  = t.PRIORITY_ID
  JOIN TICKET_STATUSES   ts ON ts.TS_ID  = t.STATUS_ID
 WHERE UPPER(t.TITLE)       LIKE '%' || UPPER(:q) || '%'
    OR UPPER(t.DESCRIPTION) LIKE '%' || UPPER(:q) || '%'
 ORDER BY t.CREATED_AT DESC, t.TICKET_ID DESC
OFFSET :page_offset ROWS FETCH NEXT :page_size ROWS ONLY;


-- ---------------------------------------------------------------------
-- 4) Tickets atrasados: creados hace más de :days días y NO cerrados
--    (Open, InProgress y Resolved cuentan como no cerrados)
--    Valor de prueba: :days = 30
-- ---------------------------------------------------------------------
SELECT t.TICKET_ID,
       t.TITLE,
       ts.TS_DESCRIPTION AS STATUS_NAME,
       tp.TP_DESCRIPTION AS PRIORITY_NAME,
       u.DISPLAY_NAME    AS CREATED_BY_NAME,
       t.CREATED_AT,
       TRUNC(SYSDATE - CAST(t.CREATED_AT AS DATE)) AS DAYS_OPEN
  FROM TICKETS t
  JOIN USERS             u  ON u.USER_ID = t.CREATED_BY
  JOIN TICKET_PRIORITIES tp ON tp.TP_ID  = t.PRIORITY_ID
  JOIN TICKET_STATUSES   ts ON ts.TS_ID  = t.STATUS_ID
 WHERE t.CREATED_AT < SYSDATE - :days       --  rango de dias para 
   AND ts.TS_ID  <> 4                        -- definimos el id 4 como cerrado o Closed
 ORDER BY t.CREATED_AT ASC, t.TICKET_ID ASC       -- los más antiguos primero
OFFSET :page_offset ROWS FETCH NEXT :page_size ROWS ONLY;

-- 4b) Resumen: atrasados por usuario (usa GROUP BY)
SELECT u.DISPLAY_NAME,
       COUNT(*) AS OVERDUE_TICKETS
  FROM TICKETS t
  JOIN USERS           u  ON u.USER_ID = t.CREATED_BY
  JOIN TICKET_STATUSES ts ON ts.TS_ID  = t.STATUS_ID
 WHERE t.CREATED_AT < SYSDATE - :days
   AND ts.TS_ID  <> 4  
 GROUP BY u.DISPLAY_NAME
 ORDER BY OVERDUE_TICKETS DESC, u.DISPLAY_NAME;