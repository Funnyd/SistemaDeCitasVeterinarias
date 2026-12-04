using System.ComponentModel.DataAnnotations;

namespace SistemaDeCitasVeterinarias.Models;

public class RegistroClienteViewModel
{
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [Required, EmailAddress] public string Correo { get; set; } = "";
    [Required, Phone] public string Telefono { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmarPassword { get; set; } = "";
}

public class RegistroVeterinarioViewModel : RegistroClienteViewModel
{
    [Required, StringLength(100)] public string Especialidad { get; set; } = "";
    [Required] public int ProvinciaId { get; set; }
    [StringLength(160)] public string? Direccion { get; set; }
    [StringLength(30)] public string? TelefonoContacto { get; set; }
    [StringLength(500)] public string? Informacion { get; set; }
}

public class IniciarSesionViewModel
{
    [Required, EmailAddress] public string Correo { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? Retorno { get; set; }
}
