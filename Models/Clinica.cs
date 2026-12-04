using System.ComponentModel.DataAnnotations;

namespace SistemaDeCitasVeterinarias.Models;

public class Cliente
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    [Required, StringLength(100)]
    public string Nombre { get; set; } = "";
    [Required, Phone]
    public string Telefono { get; set; } = "";
    [EmailAddress]
    public string? Correo { get; set; }
    public List<Mascota> Mascotas { get; set; } = new();
}

public class Mascota
{
    public int Id { get; set; }
    [Required, StringLength(60)]
    public string Nombre { get; set; } = "";
    [Required]
    public string Especie { get; set; } = "";   // Perro, Gato, Ave...
    public string? Raza { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un cliente.")]
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public List<Cita> Citas { get; set; } = new();
}

public class Veterinario
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    [Required, StringLength(100)]
    public string Nombre { get; set; } = "";
    public string? Especialidad { get; set; }
    [StringLength(160)]
    public string? Direccion { get; set; }
    [StringLength(30)]
    public string? TelefonoContacto { get; set; }
    [StringLength(500)]
    public string? Informacion { get; set; }
    public bool Activo { get; set; } = true;
    public int? ProvinciaId { get; set; }
    public Provincia? Provincia { get; set; }
    public List<Cita> Citas { get; set; } = new();
    public List<HorarioVeterinario> Horarios { get; set; } = new();
}

public class Usuario
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string NombreCompleto { get; set; } = "";
    [Required, EmailAddress, StringLength(120)]
    public string Correo { get; set; } = "";
    [Required]
    public string PasswordHash { get; set; } = "";
    [Required, StringLength(20)]
    public string Rol { get; set; } = "Cliente";
    public bool Activo { get; set; } = true;
    public Cliente? Cliente { get; set; }
    public Veterinario? Veterinario { get; set; }
}

public class Provincia
{
    public int Id { get; set; }
    [Required, StringLength(40)]
    public string Nombre { get; set; } = "";
    public List<Veterinario> Veterinarios { get; set; } = new();
}

public enum DiaSemana { Lunes = 1, Martes, Miércoles, Jueves, Viernes, Sábado, Domingo }

public class HorarioVeterinario
{
    public int Id { get; set; }
    [Required]
    public int VeterinarioId { get; set; }
    public Veterinario? Veterinario { get; set; }
    [Required]
    public DiaSemana Dia { get; set; }
    [Required]
    public TimeSpan HoraInicio { get; set; }
    [Required]
    public TimeSpan HoraFin { get; set; }
    public bool Activo { get; set; } = true;
}

public enum EstadoCita { Pendiente, Confirmada, Atendida, Cancelada }

public class Cita
{
    public int Id { get; set; }

    [Required]
    public int MascotaId { get; set; }
    public Mascota? Mascota { get; set; }

    [Required]
    public int VeterinarioId { get; set; }
    public Veterinario? Veterinario { get; set; }

    [Required, DataType(DataType.DateTime)]
    public DateTime FechaHora { get; set; }

    [Required, StringLength(200)]
    public string Motivo { get; set; } = "";   // Vacunación, control, cirugía...

    public EstadoCita Estado { get; set; } = EstadoCita.Pendiente;
    public string? Diagnostico { get; set; }
    public string? Tratamiento { get; set; }
}
