using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Controllers;

[Authorize(Roles = "Administrador")]
public class AdminController(ContextoClinica context) : Controller
{
    public async Task<IActionResult> Index(string? busqueda, string? rol, bool soloPendientes = false)
    {
        var cuentasQuery = context.Usuarios
            .Include(u => u.Cliente)
            .Include(u => u.Veterinario).ThenInclude(v => v!.Provincia)
            .Where(u => u.Rol != "Administrador").AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda)) cuentasQuery = cuentasQuery.Where(u => u.NombreCompleto.Contains(busqueda) || u.Correo.Contains(busqueda));
        if (rol is "Cliente" or "Veterinario") cuentasQuery = cuentasQuery.Where(u => u.Rol == rol);
        if (soloPendientes) cuentasQuery = cuentasQuery.Where(u => !u.Activo);
        var modelo = new AdminDashboardViewModel
        {
            ClientesActivos = await context.Usuarios.CountAsync(u => u.Rol == "Cliente" && u.Activo),
            VeterinariosActivos = await context.Usuarios.CountAsync(u => u.Rol == "Veterinario" && u.Activo),
            CuentasPendientes = await context.Usuarios.CountAsync(u => u.Rol != "Administrador" && !u.Activo),
            ClientesPendientes = await context.Usuarios.CountAsync(u => u.Rol == "Cliente" && !u.Activo),
            VeterinariosPendientes = await context.Usuarios.CountAsync(u => u.Rol == "Veterinario" && !u.Activo),
            Cuentas = await cuentasQuery.OrderBy(u => u.Activo).ThenBy(u => u.NombreCompleto).ToListAsync(),
            Busqueda = busqueda,
            Rol = rol,
            SoloPendientes = soloPendientes
        };
        return View(modelo);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var usuario = await context.Usuarios
            .Include(u => u.Cliente).ThenInclude(c => c!.Mascotas)
            .Include(u => u.Veterinario).ThenInclude(v => v!.Provincia)
            .Include(u => u.Veterinario).ThenInclude(v => v!.Horarios)
            .SingleOrDefaultAsync(u => u.Id == id && u.Rol != "Administrador");
        return usuario is null ? NotFound() : View(usuario);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id)
    {
        var usuario = await context.Usuarios
            .Include(u => u.Veterinario)
            .SingleOrDefaultAsync(u => u.Id == id && u.Rol != "Administrador");
        if (usuario is null) return NotFound();

        usuario.Activo = !usuario.Activo;
        if (usuario.Veterinario is not null)
            usuario.Veterinario.Activo = usuario.Activo;
        await context.SaveChangesAsync();

        TempData["Exito"] = usuario.Activo ? "La cuenta fue aprobada y activada." : "La cuenta fue desactivada.";
        return RedirectToAction(nameof(Index));
    }

}
