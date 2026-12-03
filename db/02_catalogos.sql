/*
  02_catalogos.sql · Tarea 1.2
  Carga los catálogos iniciales: aulas y laboratorios, categorías de equipo con su criticidad,
  y usuarios de prueba con los perfiles Reportante y Mantenimiento.

  Ejecútelo después de 01_esquema.sql. Se puede ejecutar varias veces: solo agrega lo que falta.
  Los nombres y correos de usuarios son ficticios, para pruebas.
*/
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE AveriasUnphu;
GO

-- Aulas: código de la UNPHU = 202 (edificio y campus) + número del aula.
-- La versión de prueba usa las aulas 202101 a 202112; todas tienen computadoras y la 202106 es el laboratorio de redes.
INSERT INTO dbo.aulas (codigo, nombre, edificio, tipo)
SELECT v.codigo, v.nombre, v.edificio, v.tipo
FROM (VALUES
    (N'202101', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202102', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202103', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202104', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202105', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202106', N'Laboratorio de redes',       N'Edificio 202', N'Laboratorio'),
    (N'202107', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202108', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202109', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202110', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202111', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio'),
    (N'202112', N'Laboratorio de informática', N'Edificio 202', N'Laboratorio')
) AS v (codigo, nombre, edificio, tipo)
WHERE NOT EXISTS (SELECT 1 FROM dbo.aulas a WHERE a.codigo = v.codigo);

-- Categorías de equipo. Criticidad: qué tan importante es el equipo para dar la clase.
INSERT INTO dbo.categorias_equipo (nombre, criticidad)
SELECT v.nombre, v.criticidad
FROM (VALUES
    (N'Proyector',                     N'Alta'),
    (N'Computadora',                   N'Alta'),
    (N'Red e internet',                N'Alta'),
    (N'Aire acondicionado',            N'Media'),
    (N'Iluminación',                   N'Media'),
    (N'Electricidad y tomacorrientes', N'Media'),
    (N'Audio y micrófono',             N'Media'),
    (N'Mobiliario',                    N'Baja'),
    (N'Pizarra',                       N'Baja')
) AS v (nombre, criticidad)
WHERE NOT EXISTS (SELECT 1 FROM dbo.categorias_equipo c WHERE c.nombre = v.nombre);

-- Usuarios de prueba con cada perfil.
-- Contraseña de prueba de los cuatro: Prueba2026! (solo para desarrollo y demostración).
-- Se guarda únicamente su hash PBKDF2-SHA256 con una sal distinta por usuario (ver Dominio/Claves.cs).
INSERT INTO dbo.usuarios (nombre, correo, clave_hash, perfil)
SELECT v.nombre, v.correo, v.clave_hash, v.perfil
FROM (VALUES
    (N'Docente de prueba',            N'docente.prueba@averias.local',     N'PBKDF2-SHA256$100000$jw9FrrETVkHQYzgmu0PYfw==$7qw9yRhO9a1Dftn/ESHFWHwrbuzCGipg4sQlTl/yMr0=', N'Reportante'),
    (N'Estudiante de prueba',         N'estudiante.prueba@averias.local',  N'PBKDF2-SHA256$100000$PhiDDaEJvxtAzHuoM3Cfuw==$79vw1jHyb5lPUZFKWpwj2Tqupdz2a5tN66EQQrUcI2Q=', N'Reportante'),
    (N'Técnico de mantenimiento',     N'tecnico.prueba@averias.local',     N'PBKDF2-SHA256$100000$GobYJ+c1ySgkj3m1dJ532A==$O3OkeFR2Gy6xIWFqtSfs5XbOLVyP4KLo/y683jQzBqc=', N'Mantenimiento'),
    (N'Coordinador de mantenimiento', N'coordinador.prueba@averias.local', N'PBKDF2-SHA256$100000$qfcdCWZUk/QefSSxJqFDog==$fmWjv0OucXHj+u+lC8ycRAp5cv9oq1mLl3wObH77eNU=', N'Mantenimiento')
) AS v (nombre, correo, clave_hash, perfil)
WHERE NOT EXISTS (SELECT 1 FROM dbo.usuarios u WHERE u.correo = v.correo);
GO

-- Comprobación: cantidad de registros por catálogo
SELECT N'aulas' AS catalogo, COUNT(*) AS registros FROM dbo.aulas
UNION ALL SELECT N'categorias_equipo', COUNT(*) FROM dbo.categorias_equipo
UNION ALL SELECT N'usuarios (Reportante)', COUNT(*) FROM dbo.usuarios WHERE perfil = N'Reportante'
UNION ALL SELECT N'usuarios (Mantenimiento)', COUNT(*) FROM dbo.usuarios WHERE perfil = N'Mantenimiento';
GO
