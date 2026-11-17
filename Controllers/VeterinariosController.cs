using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Controllers;

public class VeterinariosController(ContextoClinica context) : Controller
{
    public async Task<IActionResult> Index()
        => View(await context.Veterinarios.AsNoTracking()
            .OrderBy(v => v.Nombre).ToListAsync());

    public IActionResult Crear() => View(new Veterinario());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear([Bind("Nombre,Especialidad,Activo")] Veterinario veterinario)
    {
        veterinario.Nombre = veterinario.Nombre?.Trim() ?? "";
        veterinario.Especialidad = veterinario.Especialidad?.Trim() ?? "";

        // Los campos del script SQL se definen como varchar(20).
        if (veterinario.Nombre.Length is 0 or > 20)
            ModelState.AddModelError(nameof(Veterinario.Nombre), "El nombre debe tener entre 1 y 20 caracteres.");
        if (veterinario.Especialidad.Length > 20)
            ModelState.AddModelError(nameof(Veterinario.Especialidad), "La especialidad admite hasta 20 caracteres.");

        if (!ModelState.IsValid) return View(veterinario);

        context.Veterinarios.Add(veterinario);
        await context.SaveChangesAsync();
        TempData["Mensaje"] = "Veterinario registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
