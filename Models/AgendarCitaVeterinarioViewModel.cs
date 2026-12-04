using System.ComponentModel.DataAnnotations;

namespace SistemaDeCitasVeterinarias.Models;

public class AgendarCitaVeterinarioViewModel
{
    [Required, StringLength(100)]
    public string ClienteNombre { get; set; } = "";
    [Required, Phone, StringLength(30)]
    public string ClienteTelefono { get; set; } = "";
    [EmailAddress, StringLength(120)]
    public string? ClienteCorreo { get; set; }
    [Required, StringLength(60)]
    public string MascotaNombre { get; set; } = "";
    [Required, StringLength(30)]
    public string MascotaEspecie { get; set; } = "Perro";
    [StringLength(60)]
    public string? MascotaRaza { get; set; }
    [Required, DataType(DataType.DateTime)]
    public DateTime FechaHora { get; set; } = DateTime.Today.AddDays(1).AddHours(9);
    [Required, StringLength(200)]
    public string Motivo { get; set; } = "Consulta general";
}
