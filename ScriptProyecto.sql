
IF DB_ID(N'SISTEMA_CITAS_VETERINARIAS') IS NULL
    CREATE DATABASE SISTEMA_CITAS_VETERINARIAS

GO

USE SISTEMA_CITAS_VETERINARIAS

GO



IF OBJECT_ID(N'CLIENTES', N'U') IS NULL
CREATE TABLE CLIENTES (
    Id int PRIMARY KEY identity (1,1) not null,
    Nombre varchar(20) not null,
	Telefono varchar(20) not null,
	Correo varchar(30) not null,
);

IF OBJECT_ID(N'VETERINARIOS', N'U') IS NULL
CREATE TABLE VETERINARIOS (
    Id int PRIMARY KEY identity (1,1) not null,
    Nombre varchar(20) not null,
	Especialidad varchar(20) not null,
	Activo bit not null,
);

IF OBJECT_ID(N'USUARIOS', N'U') IS NULL
CREATE TABLE USUARIOS (
    Id int PRIMARY KEY identity (1,1) not null,
    NombreCompleto varchar(100) not null,
    Correo varchar(120) not null UNIQUE,
    PasswordHash varchar(500) not null,
    Rol varchar(20) not null,
    Activo bit not null DEFAULT 1
);

IF COL_LENGTH(N'CLIENTES', N'UsuarioId') IS NULL
    ALTER TABLE CLIENTES ADD UsuarioId int NULL;
IF OBJECT_ID(N'FK_CLIENTES_USUARIOS', N'F') IS NULL
    ALTER TABLE CLIENTES ADD CONSTRAINT FK_CLIENTES_USUARIOS FOREIGN KEY (UsuarioId) REFERENCES USUARIOS(Id) ON DELETE SET NULL;

IF OBJECT_ID(N'PROVINCIAS', N'U') IS NULL
CREATE TABLE PROVINCIAS (
    Id int PRIMARY KEY identity (1,1) not null,
    Nombre varchar(40) not null UNIQUE
);

IF COL_LENGTH(N'VETERINARIOS', N'ProvinciaId') IS NULL
    ALTER TABLE VETERINARIOS ADD ProvinciaId int NULL;
IF COL_LENGTH(N'VETERINARIOS', N'UsuarioId') IS NULL
    ALTER TABLE VETERINARIOS ADD UsuarioId int NULL;
IF COL_LENGTH(N'VETERINARIOS', N'Direccion') IS NULL
    ALTER TABLE VETERINARIOS ADD Direccion varchar(160) NULL;
IF COL_LENGTH(N'VETERINARIOS', N'TelefonoContacto') IS NULL
    ALTER TABLE VETERINARIOS ADD TelefonoContacto varchar(30) NULL;
IF COL_LENGTH(N'VETERINARIOS', N'Informacion') IS NULL
    ALTER TABLE VETERINARIOS ADD Informacion varchar(500) NULL;
IF OBJECT_ID(N'FK_VETERINARIOS_USUARIOS', N'F') IS NULL
    ALTER TABLE VETERINARIOS ADD CONSTRAINT FK_VETERINARIOS_USUARIOS FOREIGN KEY (UsuarioId) REFERENCES USUARIOS(Id) ON DELETE SET NULL;

IF OBJECT_ID(N'FK_VETERINARIOS_PROVINCIAS', N'F') IS NULL
    ALTER TABLE VETERINARIOS ADD CONSTRAINT FK_VETERINARIOS_PROVINCIAS
        FOREIGN KEY (ProvinciaId) REFERENCES PROVINCIAS(Id) ON DELETE SET NULL;

IF OBJECT_ID(N'HORARIOS_VETERINARIOS', N'U') IS NULL
CREATE TABLE HORARIOS_VETERINARIOS (
    Id int PRIMARY KEY identity (1,1) not null,
    VeterinarioId int not null,
    Dia int not null,
    HoraInicio time not null,
    HoraFin time not null,
    Activo bit not null DEFAULT 1,
    CONSTRAINT FK_HORARIOS_VETERINARIOS FOREIGN KEY (VeterinarioId)
        REFERENCES VETERINARIOS(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_HORARIO_VETERINARIO_DIA UNIQUE (VeterinarioId, Dia)
);

IF NOT EXISTS (SELECT 1 FROM PROVINCIAS)
INSERT INTO PROVINCIAS (Nombre) VALUES
('San José'), ('Alajuela'), ('Cartago'), ('Heredia'),
('Guanacaste'), ('Puntarenas'), ('Limón');

IF OBJECT_ID(N'MASCOTAS', N'U') IS NULL
CREATE TABLE MASCOTAS (
    Id int PRIMARY KEY identity (1,1) not null,
    Nombre varchar(20) not null,
	Especie varchar(20) not null,
	Raza varchar(20) not null,
	ClienteId INT FOREIGN KEY REFERENCES Clientes(Id) not null
);

IF OBJECT_ID(N'CITAS', N'U') IS NULL
CREATE TABLE CITAS (
    Id int PRIMARY KEY identity (1,1) not null,
    MascotaId INT FOREIGN KEY REFERENCES Mascotas(Id) not null,
	VeterinarioId INT FOREIGN KEY REFERENCES Veterinarios(Id) not null,
    FechaHora DATETIME not null,
    Motivo NVARCHAR(200) not null,
    Estado NVARCHAR(20) DEFAULT 'Pendiente' not null,
	Diagnostico NVARCHAR(100) ,
    Tratamiento NVARCHAR(100)
);
