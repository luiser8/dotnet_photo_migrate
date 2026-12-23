-- Base local para probar la aplicación sin tocar PRD. Se puede ejecutar más de una vez.
-- Solo incluye lo que usa la aplicación: la tabla Alumnos (mínima) y SP_Update_newFotos.
IF DB_ID('FotosLocal') IS NULL
	CREATE DATABASE [FotosLocal];
GO
USE [FotosLocal]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.Alumnos') IS NULL
	CREATE TABLE [dbo].[Alumnos] (
		IdAl INT IDENTITY(1,1) PRIMARY KEY,
		Cedula VARCHAR(25) NOT NULL,
		Foto IMAGE NULL
	);
GO
CREATE OR ALTER PROCEDURE [dbo].[SP_Update_newFotos]
	@Cedula VARCHAR(25) = NULL,
	@NewFoto IMAGE = NULL
AS
SET NOCOUNT ON;
BEGIN
	BEGIN TRY
		IF @Cedula IS NOT NULL AND @NewFoto IS NOT NULL
		BEGIN
			UPDATE [dbo].[Alumnos] SET Foto = @NewFoto WHERE Cedula = @Cedula;
			SELECT TOP 1 IdAl FROM Alumnos WHERE Cedula = @Cedula;
		END
	END TRY
	BEGIN CATCH
		SELECT ERROR_MESSAGE() AS ERROR, ERROR_NUMBER() AS ERROR_NRO
	END CATCH;
END
GO
-- Cédulas de prueba: agregar aquí las que se quieran usar.
INSERT INTO [dbo].[Alumnos] (Cedula)
SELECT v.Cedula
FROM (VALUES ('10000001'), ('10000002'), ('10000003')) AS v(Cedula)
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Alumnos] a WHERE a.Cedula = v.Cedula);
GO
