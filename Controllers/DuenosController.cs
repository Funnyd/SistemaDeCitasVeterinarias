using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Controllers;

public class DuenosController(ContextoClinica context) : Controller
{
    public async Task<IActionResult> Index()
        => View(await context.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync());

    public IActionResult Crear(bool paraMascota = false)
        => View(new RegistrarDuenoViewModel { ParaMascota = paraMascota });

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var cliente = await context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (cliente is null) return NotFound();

        return View(new RegistrarDuenoViewModel
        {
            Nombre = cliente.Nombre,
            Telefono = cliente.Telefono,
            Correo = cliente.Correo
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, RegistrarDuenoViewModel datos)
    {
        if (!ModelState.IsValid) return View(datos);

        var cliente = await context.Clientes.FirstOrDefaultAsync(c => c.Id == id);
        if (cliente is null) return NotFound();

        cliente.Nombre = datos.Nombre.Trim();
        cliente.Telefono = datos.Telefono.Trim();
        cliente.Correo = datos.Correo?.Trim() ?? "";
        await context.SaveChangesAsync();

        TempData["Mensaje"] = "Información del dueño actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(RegistrarDuenoViewModel datos)
    {
        if (!ModelState.IsValid) return View(datos);
        var cliente = new Cliente
        {
            Nombre = datos.Nombre.Trim(),
            Telefono = datos.Telefono.Trim(),
            // Compatible con Correo NOT NULL en el SQL existente.
            Correo = datos.Correo?.Trim() ?? ""
        };
        context.Clientes.Add(cliente);
        await context.SaveChangesAsync();
        TempData["Mensaje"] = "Dueño registrado correctamente.";
        return datos.ParaMascota
            ? RedirectToAction("Crear", "Mascotas", new { clienteId = cliente.Id })
            : RedirectToAction(nameof(Index));
    }
}
