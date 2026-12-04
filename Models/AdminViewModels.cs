namespace SistemaDeCitasVeterinarias.Models;

public class AdminDashboardViewModel
{
    public int ClientesActivos { get; set; }
    public int VeterinariosActivos { get; set; }
    public int CuentasPendientes { get; set; }
    public int ClientesPendientes { get; set; }
    public int VeterinariosPendientes { get; set; }
    public List<Usuario> Cuentas { get; set; } = new();
    public string? Busqueda { get; set; }
    public string? Rol { get; set; }
    public bool SoloPendientes { get; set; }
}
