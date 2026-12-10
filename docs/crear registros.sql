
-- Usuarios de prueba (solo para desarrollo). La contraseña en texto plano va en el comentario;
-- en la base solo se guarda el hash bcrypt.
INSERT INTO USERS (EMAIL, DISPLAY_NAME, PASSWORD_HASH) VALUES ('felipe.maldonado@empresa.cl', 'Felipe Maldonado', '$2b$11$.LjwVKXYqDsF5SeoZX0B5OnVgZCixU4LEzbu2T0DPJXrgj4ULGHXi'); -- password: Demo123!
INSERT INTO USERS (EMAIL, DISPLAY_NAME, PASSWORD_HASH) VALUES ('fabian.quinteros@empresa.cl', 'Fabian Quinteros', '$2b$11$.LjwVKXYqDsF5SeoZX0B5OnVgZCixU4LEzbu2T0DPJXrgj4ULGHXi'); -- password: Demo123!
INSERT INTO USERS (EMAIL, DISPLAY_NAME, PASSWORD_HASH) VALUES ('eduardo.pohl@empresa.cl', 'Eduardo Pohl', '$2b$11$.LjwVKXYqDsF5SeoZX0B5OnVgZCixU4LEzbu2T0DPJXrgj4ULGHXi'); -- password: Demo123!
INSERT INTO USERS (EMAIL, DISPLAY_NAME, PASSWORD_HASH) VALUES ('diego.galvez@empresa.cl', 'Diego Galvez', '$2b$11$.LjwVKXYqDsF5SeoZX0B5OnVgZCixU4LEzbu2T0DPJXrgj4ULGHXi'); -- password: Demo123!
INSERT INTO USERS (EMAIL, DISPLAY_NAME, PASSWORD_HASH) VALUES ('catalina.monsalve@empresa.cl', 'Catalina Monsalve', '$2b$11$.LjwVKXYqDsF5SeoZX0B5OnVgZCixU4LEzbu2T0DPJXrgj4ULGHXi'); -- password: Demo123!

-- 200 tickets repartidos entre usuarios, prioridades, estados y últimos ~90 días
BEGIN
    FOR i IN 1 .. 100 LOOP
        INSERT INTO TICKETS (TITLE, DESCRIPTION, PRIORITY_ID, STATUS_ID, CREATED_AT, UPDATED_AT, CREATED_BY)
        VALUES (
            'Ticket de prueba ' || i,
            'Descripción de prueba para el ticket número ' || i || '. Falla en el módulo de ' ||
                CASE MOD(i, 4) WHEN 0 THEN 'facturación' WHEN 1 THEN 'inventario'
                               WHEN 2 THEN 'reportes'    ELSE 'autenticación' END || '.',
            CASE MOD(i, 4) WHEN 0 THEN 1 WHEN 1 THEN 2
                           WHEN 2 THEN 3 ELSE 4 END,   -- Low/Medium/High/Critical
            CASE MOD(i, 5) WHEN 0 THEN 1 WHEN 1 THEN 2
                           WHEN 2 THEN 3 WHEN 3 THEN 4 ELSE 1 END,   -- Open/InProgress/Resolved/Closed
            SYSTIMESTAMP - NUMTODSINTERVAL(MOD(i * 7, 90), 'DAY'),
            SYSTIMESTAMP - NUMTODSINTERVAL(MOD(i * 7, 90), 'DAY'),
            (SELECT USER_ID FROM USERS
              WHERE EMAIL = CASE MOD(i, 5)
                                WHEN 0 THEN 'felipe.maldonado@empresa.cl'
                                WHEN 1 THEN 'fabian.quinteros@empresa.cl'
                                WHEN 2 THEN 'eduardo.pohl@empresa.cl'
                                WHEN 3 THEN 'diego.galvez@empresa.cl'
                                ELSE        'catalina.monsalve@empresa.cl' END)
        );
    END LOOP;
END;