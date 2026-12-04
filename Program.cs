using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Cuenta/IniciarSesion";
        options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();
builder.Services.AddDbContext<ContextoClinica>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ConexionSQL")));

var app = builder.Build();

// Actualiza el esquema de instalaciones existentes sin eliminar datos.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ContextoClinica>();
    db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'USUARIOS', N'U') IS NULL
CREATE TABLE USUARIOS (Id int PRIMARY KEY IDENTITY(1,1), NombreCompleto varchar(100) NOT NULL, Correo varchar(120) NOT NULL UNIQUE, PasswordHash varchar(500) NOT NULL, Rol varchar(20) NOT NULL, Activo bit NOT NULL DEFAULT 1);
IF COL_LENGTH(N'CLIENTES', N'UsuarioId') IS NULL ALTER TABLE CLIENTES ADD UsuarioId int NULL;
IF COL_LENGTH(N'VETERINARIOS', N'UsuarioId') IS NULL ALTER TABLE VETERINARIOS ADD UsuarioId int NULL;
IF COL_LENGTH(N'VETERINARIOS', N'Nombre') IS NOT NULL ALTER TABLE VETERINARIOS ALTER COLUMN Nombre varchar(100) NOT NULL;
IF COL_LENGTH(N'VETERINARIOS', N'Especialidad') IS NOT NULL ALTER TABLE VETERINARIOS ALTER COLUMN Especialidad varchar(100) NULL;
IF COL_LENGTH(N'VETERINARIOS', N'Direccion') IS NULL ALTER TABLE VETERINARIOS ADD Direccion varchar(160) NULL;
IF COL_LENGTH(N'VETERINARIOS', N'TelefonoContacto') IS NULL ALTER TABLE VETERINARIOS ADD TelefonoContacto varchar(30) NULL;
IF COL_LENGTH(N'VETERINARIOS', N'Informacion') IS NULL ALTER TABLE VETERINARIOS ADD Informacion varchar(500) NULL;
IF OBJECT_ID(N'PROVINCIAS', N'U') IS NULL CREATE TABLE PROVINCIAS (Id int PRIMARY KEY IDENTITY(1,1), Nombre varchar(40) NOT NULL UNIQUE);
IF COL_LENGTH(N'VETERINARIOS', N'ProvinciaId') IS NULL ALTER TABLE VETERINARIOS ADD ProvinciaId int NULL;
IF OBJECT_ID(N'HORARIOS_VETERINARIOS', N'U') IS NULL CREATE TABLE HORARIOS_VETERINARIOS (Id int PRIMARY KEY IDENTITY(1,1), VeterinarioId int NOT NULL, Dia int NOT NULL, HoraInicio time NOT NULL, HoraFin time NOT NULL, Activo bit NOT NULL DEFAULT 1, CONSTRAINT UQ_HORARIO_VETERINARIO_DIA UNIQUE (VeterinarioId, Dia));
IF OBJECT_ID(N'FK_CLIENTES_USUARIOS', N'F') IS NULL ALTER TABLE CLIENTES ADD CONSTRAINT FK_CLIENTES_USUARIOS FOREIGN KEY (UsuarioId) REFERENCES USUARIOS(Id) ON DELETE SET NULL;
IF OBJECT_ID(N'FK_VETERINARIOS_USUARIOS', N'F') IS NULL ALTER TABLE VETERINARIOS ADD CONSTRAINT FK_VETERINARIOS_USUARIOS FOREIGN KEY (UsuarioId) REFERENCES USUARIOS(Id) ON DELETE SET NULL;
IF OBJECT_ID(N'FK_VETERINARIOS_PROVINCIAS', N'F') IS NULL ALTER TABLE VETERINARIOS ADD CONSTRAINT FK_VETERINARIOS_PROVINCIAS FOREIGN KEY (ProvinciaId) REFERENCES PROVINCIAS(Id) ON DELETE SET NULL;
IF OBJECT_ID(N'FK_HORARIOS_VETERINARIOS', N'F') IS NULL ALTER TABLE HORARIOS_VETERINARIOS ADD CONSTRAINT FK_HORARIOS_VETERINARIOS FOREIGN KEY (VeterinarioId) REFERENCES VETERINARIOS(Id) ON DELETE CASCADE;
IF NOT EXISTS (SELECT 1 FROM PROVINCIAS) INSERT INTO PROVINCIAS (Nombre) VALUES ('San José'), ('Alajuela'), ('Cartago'), ('Heredia'), ('Guanacaste'), ('Puntarenas'), ('Limón');");

    var adminEmail = app.Configuration["Administrador:Correo"] ?? "admin@petsalud.local";
    var adminPassword = app.Configuration["Administrador:Password"] ?? "CambiarAdmin2026!";
    if (!db.Usuarios.Any(u => u.Correo == adminEmail))
    {
        var administrador = new Usuario { NombreCompleto = "Administrador PetSalud", Correo = adminEmail, Rol = "Administrador", Activo = true };
        administrador.PasswordHash = new PasswordHasher<Usuario>().HashPassword(administrador, adminPassword);
        db.Usuarios.Add(administrador);
        db.SaveChanges();
    }

    // Datos demostrativos para que el directorio tenga contenido desde el primer uso.
    // Son perfiles ficticios y solo se insertan si todavía no existen.
    var provincias = db.Provincias.ToDictionary(p => p.Nombre, StringComparer.OrdinalIgnoreCase);
    var veterinariosDemo = new[]
    {
        ("Dra. Valeria Rojas", "Medicina interna", "San José", "Clínica Vet Pinares, 200 m este del parque de Curridabat", "+506 2228-4100", "Atención integral para perros y gatos, medicina preventiva y seguimiento de pacientes adultos."),
        ("Dr. Andrés Villalobos", "Dermatología veterinaria", "San José", "Barrio Escalante, avenida 7, calle 33", "+506 2253-7820", "Consulta dermatológica, alergias, cuidado de piel y tratamientos especializados."),
        ("Dra. Sofía Jiménez", "Medicina felina", "Alajuela", "Centro de Alajuela, 150 m norte de la Catedral", "+506 2430-1165", "Espacio dedicado al bienestar felino, vacunación, nutrición y medicina preventiva."),
        ("Dr. Mauricio Cordero", "Cirugía y emergencias", "Alajuela", "San Rafael de Alajuela, contiguo al centro comercial", "+506 2441-9088", "Atención de emergencias, cirugía de tejidos blandos y hospitalización."),
        ("Dra. Camila Araya", "Medicina preventiva", "Cartago", "Cartago centro, frente al parque de Las Ruinas", "+506 2551-6340", "Vacunación, desparasitación, chequeos generales y planes de salud para mascotas."),
        ("Dr. Esteban Solano", "Traumatología", "Cartago", "La Lima de Cartago, edificio Los Cipreses local 4", "+506 2591-2477", "Evaluación musculoesquelética, rehabilitación y atención de lesiones."),
        ("Dra. Natalia Méndez", "Medicina interna", "Heredia", "San Francisco de Heredia, 100 m oeste de la plaza", "+506 2260-5182", "Diagnóstico clínico, laboratorio básico y acompañamiento para pacientes crónicos."),
        ("Dr. Diego Zúñiga", "Odontología veterinaria", "Heredia", "Mercedes Norte, calle principal, local 8", "+506 2237-9041", "Limpieza dental, prevención periodontal y procedimientos odontológicos."),
        ("Dra. Mariana Campos", "Medicina tropical", "Guanacaste", "Liberia, barrio Los Ángeles, diagonal al polideportivo", "+506 2666-3190", "Atención de mascotas de la región, prevención de enfermedades y visitas programadas."),
        ("Dr. Pablo Salazar", "Animales exóticos", "Guanacaste", "Playas del Coco, calle principal, frente al mercado", "+506 2670-4428", "Atención para aves, reptiles y pequeños mamíferos, además de consulta general."),
        ("Dra. Fernanda Quesada", "Medicina general", "Puntarenas", "Puntarenas centro, 100 m sur del mercado municipal", "+506 2661-7805", "Consulta general, vacunación y orientación para el cuidado de perros y gatos."),
        ("Dr. Ricardo Alfaro", "Cirugía veterinaria", "Puntarenas", "Barranca, avenida Central, contiguo a la estación de servicio", "+506 2663-1254", "Procedimientos quirúrgicos, curaciones y atención de casos que requieren seguimiento."),
        ("Dra. Laura Chaves", "Medicina general", "Limón", "Limón centro, barrio Santa Eduviges, calle 4", "+506 2758-6402", "Atención cercana para controles, vacunación y cuidado preventivo de mascotas."),
        ("Dr. Sebastián Mora", "Emergencias veterinarias", "Limón", "Guápiles, 200 m norte del parque central", "+506 2710-8836", "Consulta de urgencias, estabilización y atención fuera de horario con cita previa."),
        ("Dra. Paula Brenes", "Nutrición veterinaria", "San José", "Santa Ana, centro comercial Valle Dorado, local 3", "+506 2282-4510", "Planes nutricionales, control de peso y acompañamiento para mascotas con necesidades especiales."),
        ("Dr. Luis Herrera", "Medicina general", "Alajuela", "Grecia, 100 m sur de la iglesia católica", "+506 2494-2076", "Consulta general, medicina preventiva y seguimiento personalizado para cada paciente."),
        ("Dra. Andrea Vargas", "Rehabilitación", "Cartago", "El Carmen de Cartago, calle Los Ángeles", "+506 2552-8194", "Fisioterapia, recuperación postoperatoria y programas de movilidad para mascotas."),
        ("Dr. Gabriel Porras", "Medicina felina", "Heredia", "Belén, avenida 2, frente al parque de La Asunción", "+506 2239-6712", "Consulta especializada para gatos, manejo amable y prevención de enfermedades frecuentes."),
        ("Dra. Irene Montero", "Dermatología veterinaria", "Guanacaste", "Nicoya, barrio San Martín, 300 m este del parque", "+506 2685-3044", "Diagnóstico de alergias, problemas de piel y cuidado dermatológico en climas cálidos."),
        ("Dr. Nicolás Roldán", "Medicina de perros", "Puntarenas", "Quepos, avenida primera, junto a la terminal de buses", "+506 2777-9160", "Consulta general, vacunación y atención preventiva para perros de todas las edades."),
        ("Dra. Carolina Sequeira", "Medicina preventiva", "Limón", "Siquirres, 150 m oeste del parque central", "+506 2768-2251", "Chequeos, vacunas, desparasitación y orientación para una vida saludable.")
    };

    foreach (var dato in veterinariosDemo)
    {
        if (!provincias.TryGetValue(dato.Item3, out var provincia) || db.Veterinarios.Any(v => v.Nombre == dato.Item1))
            continue;

        var veterinario = new SistemaDeCitasVeterinarias.Models.Veterinario
        {
            Nombre = dato.Item1,
            Especialidad = dato.Item2,
            Direccion = dato.Item4,
            TelefonoContacto = dato.Item5,
            Informacion = dato.Item6,
            ProvinciaId = provincia.Id,
            Activo = true
        };
        db.Veterinarios.Add(veterinario);
        db.SaveChanges();

        foreach (var dia in new[] { DiaSemana.Lunes, DiaSemana.Martes, DiaSemana.Miércoles, DiaSemana.Jueves, DiaSemana.Viernes })
            db.HorariosVeterinarios.Add(new HorarioVeterinario { VeterinarioId = veterinario.Id, Dia = dia, HoraInicio = new TimeSpan(8, 0, 0), HoraFin = new TimeSpan(17, 0, 0), Activo = true });
        db.HorariosVeterinarios.Add(new HorarioVeterinario { VeterinarioId = veterinario.Id, Dia = DiaSemana.Sábado, HoraInicio = new TimeSpan(8, 0, 0), HoraFin = new TimeSpan(12, 0, 0), Activo = true });
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Citas/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Directorio}/{action=Index}/{id?}");

app.Run();
