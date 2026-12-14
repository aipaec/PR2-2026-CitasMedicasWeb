/*
  OSCORP Medical - actualización aditiva de datos de pacientes y especialidades.
  Ejecutar una sola vez en oscorp_db. No elimina ni recrea tablas ni registros.
*/
USE oscorp_db;
GO

IF COL_LENGTH('dbo.pacientes', 'edad') IS NULL
    ALTER TABLE dbo.pacientes ADD edad INT NULL;
IF COL_LENGTH('dbo.pacientes', 'sexo') IS NULL
    ALTER TABLE dbo.pacientes ADD sexo VARCHAR(20) NULL;
IF COL_LENGTH('dbo.pacientes', 'telefono') IS NULL
    ALTER TABLE dbo.pacientes ADD telefono VARCHAR(30) NULL;
IF COL_LENGTH('dbo.pacientes', 'direccion') IS NULL
    ALTER TABLE dbo.pacientes ADD direccion VARCHAR(180) NULL;
IF COL_LENGTH('dbo.pacientes', 'antecedentes_medicos') IS NULL
    ALTER TABLE dbo.pacientes ADD antecedentes_medicos VARCHAR(1000) NULL;

IF COL_LENGTH('dbo.citas_medicas', 'sintomas') IS NULL
    ALTER TABLE dbo.citas_medicas ADD sintomas VARCHAR(1000) NULL;
IF COL_LENGTH('dbo.citas_medicas', 'alergias') IS NULL
    ALTER TABLE dbo.citas_medicas ADD alergias VARCHAR(500) NULL;
IF COL_LENGTH('dbo.citas_medicas', 'medicamentos_actuales') IS NULL
    ALTER TABLE dbo.citas_medicas ADD medicamentos_actuales VARCHAR(500) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Medicina General')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Medicina General', 'Atención primaria y preventiva');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Pediatría')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Pediatría', 'Atención de niños y adolescentes');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Cardiología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Cardiología', 'Corazón y sistema circulatorio');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Dermatología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Dermatología', 'Piel, cabello y uñas');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Neurología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Neurología', 'Sistema nervioso');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Ginecología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Ginecología', 'Salud ginecológica');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Oftalmología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Oftalmología', 'Salud visual');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Traumatología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Traumatología', 'Huesos, articulaciones y músculos');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Psiquiatría')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Psiquiatría', 'Salud mental');
IF NOT EXISTS (SELECT 1 FROM dbo.especialidades WHERE nombre = 'Odontología')
    INSERT INTO dbo.especialidades(nombre, descripcion) VALUES ('Odontología', 'Salud bucal y dental');
GO

IF COL_LENGTH('dbo.doctores', 'aprobado') IS NULL
    ALTER TABLE dbo.doctores ADD aprobado BIT NOT NULL CONSTRAINT DF_doctores_aprobado DEFAULT (1);
GO

IF COL_LENGTH('dbo.citas_medicas', 'antecedentes_registrados') IS NULL
    ALTER TABLE dbo.citas_medicas ADD antecedentes_registrados NVARCHAR(1000) NULL;
IF COL_LENGTH('dbo.citas_medicas', 'medicamentos_registrados') IS NULL
    ALTER TABLE dbo.citas_medicas ADD medicamentos_registrados NVARCHAR(1000) NULL;
GO
