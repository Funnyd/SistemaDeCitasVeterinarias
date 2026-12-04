using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;

namespace SistemaDeCitasVeterinarias.Controllers;

public class DirectorioController(ContextoClinica context) : Controller
{
    public async Task<IActionResult> Index(int? provinciaId, string? busqueda, string? especialidad)
    {
        var query = context.Veterinarios.AsNoTracking().Include(v => v.Provincia).Include(v => v.Horarios).Where(v => v.Activo).AsQueryable();
        if (provinciaId.HasValue) query = query.Where(v => v.ProvinciaId == provinciaId);
        if (!string.IsNullOrWhiteSpace(busqueda))
            query = query.Where(v => v.Nombre.Contains(busqueda) || (v.Direccion != null && v.Direccion.Contains(busqueda)));
        if (!string.IsNullOrWhiteSpace(especialidad))
            query = query.Where(v => v.Especialidad == especialidad);
        ViewBag.Provincias = await context.Provincias.OrderBy(p => p.Nombre).ToListAsync();
        ViewBag.ProvinciaSeleccionada = provinciaId;
        ViewBag.Busqueda = busqueda;
        ViewBag.Especialidad = especialidad;
        ViewBag.Especialidades = await context.Veterinarios.Where(v => v.Activo && v.Especialidad != null)
            .Select(v => v.Especialidad!).Distinct().OrderBy(e => e).ToListAsync();
        return View(await query.OrderBy(v => v.Nombre).ToListAsync());
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var veterinario = await context.Veterinarios.AsNoTracking().Include(v => v.Provincia).Include(v => v.Horarios)
            .SingleOrDefaultAsync(v => v.Id == id && v.Activo);
        return veterinario is null ? NotFound() : View(veterinario);
    }
}
