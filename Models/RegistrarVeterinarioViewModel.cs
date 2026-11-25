using System.ComponentModel.DataAnnotations;

namespace SistemaDeCitasVeterinarias.Models;

public class RegistrarVeterinarioViewModel
{
    // Límites de VETERINARIOS en ScriptProyecto.sql.
    [Required(ErrorMessage = "Ingrese el nombre del veterinario.")]
    [StringLength(20, ErrorMessage = "El nombre admite hasta 20 caracteres.")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Ingrese la especialidad del veterinario.")]
    [StringLength(20, ErrorMessage = "La especialidad admite hasta 20 caracteres.")]
    public string Especialidad { get; set; } = "";

    [Display(Name = "Disponible para atender citas")]
    public bool Activo { get; set; } = true;
}
