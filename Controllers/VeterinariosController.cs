using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Controllers;

public class VeterinariosController(ContextoClinica context) : Controller
{
    // MV-01: listar y consultar veterinarios
    public async Task<IActionResult> Index(string? buscar)
    {
        var consulta = context.Veterinarios.AsNoTracking().Include(v => v.Citas).AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            consulta = consulta.Where(v => v.Nombre.Contains(texto)
                || (v.Especialidad != null && v.Especialidad.Contains(texto)));
        }

        ViewBag.Buscar = buscar;
        return View(await consulta.OrderBy(v => v.Nombre).ToListAsync());
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var veterinario = await context.Veterinarios.AsNoTracking()
            .Include(v => v.Citas).ThenInclude(c => c.Mascota)
            .SingleOrDefaultAsync(v => v.Id == id);
        return veterinario is null ? NotFound() : View(veterinario);
    }

    public async Task<IActionResult> Editar(int id)
    {
        var veterinario = await context.Veterinarios.FindAsync(id);
        return View(veterinario);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, Veterinario vet)
    {
        if (id != vet.Id) return NotFound();

        var vetExistente = await context.Veterinarios.FindAsync(id);
        if (vetExistente == null) return NotFound();

        vetExistente.Nombre = vet.Nombre;
        vetExistente.Especialidad = vet.Especialidad;
        vetExistente.Activo = vet.Activo;
        await context.SaveChangesAsync();
        TempData["Exito"] = "El veterinario se modificó exitosamente.";
        return RedirectToAction(nameof(Index));
    }

    // MV-02: registrar veterinarios
    public IActionResult Crear() => View(new RegistrarVeterinarioViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(RegistrarVeterinarioViewModel datos)
    {
        var nombre = datos.Nombre?.Trim() ?? "";
        var especialidad = datos.Especialidad?.Trim() ?? "";

        if (ModelState.IsValid && nombre.Length == 0)
            ModelState.AddModelError(nameof(datos.Nombre), "Ingrese el nombre del veterinario.");
        if (ModelState.IsValid && especialidad.Length == 0)
            ModelState.AddModelError(nameof(datos.Especialidad), "Ingrese la especialidad del veterinario.");
        if (ModelState.IsValid && await context.Veterinarios.AnyAsync(v => v.Nombre == nombre))
            ModelState.AddModelError(nameof(datos.Nombre), "Ya existe un veterinario registrado con ese nombre.");

        if (!ModelState.IsValid) return View(datos);

        context.Veterinarios.Add(new Veterinario
        {
            Nombre = nombre,
            Especialidad = especialidad,
            Activo = datos.Activo
        });

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "No se pudo guardar el veterinario. Intente de nuevo.");
            return View(datos);
        }

        TempData["Mensaje"] = "Veterinario registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Eliminar(int id)
    {
        var veterinario = await context.Veterinarios.AsNoTracking().Include(m => m.Citas)
            .SingleOrDefaultAsync(m => m.Id == id);
        if (veterinario is null) return NotFound();
        ViewBag.TieneCitas = await context.Citas.AnyAsync(c => c.VeterinarioId == id);
        return View(veterinario);
    }

    [HttpPost, ActionName("Eliminar"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarConfirmado(int id)
    {
        var veterinario = await context.Veterinarios.FindAsync(id);
        if (veterinario is null) return NotFound();
        if (await context.Citas.AnyAsync(c => c.VeterinarioId == id))
        {
            TempData["Error"] = "No se puede eliminar un veterinario con citas asociadas, incluso canceladas.";
            return RedirectToAction(nameof(Eliminar), new { id });
        }
        context.Veterinarios.Remove(veterinario);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "No se pudo eliminar el veterinario. Compruebe si tiene registros asociados e inténtelo de nuevo.";
            return RedirectToAction(nameof(Eliminar), new { id });
        }
        TempData["Mensaje"] = "Veterinario eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
