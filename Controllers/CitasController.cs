using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Models;
using SistemaDeCitasVeterinarias.Data;
using System;

namespace SistemaDeCitasVeterinarias.Controllers;

public class CitasController : Controller
{
    private readonly ContextoClinica _context;
    public CitasController(ContextoClinica context) => _context = context;

    public async Task<IActionResult> Index(DateTime? fecha, int? veterinarioId, EstadoCita? estado)
    {
        var query = _context.Citas
            .Include(c => c.Mascota).ThenInclude(m => m!.Cliente)
            .Include(c => c.Veterinario)
            .AsQueryable();

        if (fecha.HasValue)
            query = query.Where(c => c.FechaHora.Date == fecha.Value.Date);
        if (veterinarioId.HasValue)
            query = query.Where(c => c.VeterinarioId == veterinarioId);
        if (estado.HasValue)
            query = query.Where(c => c.Estado == estado.Value);

        ViewBag.Veterinarios = new SelectList(
            _context.Veterinarios.Where(v => v.Activo), "Id", "Nombre", veterinarioId);
        ViewBag.Estados = new SelectList(Enum.GetValues<EstadoCita>(), estado);

        return View(await query.OrderBy(c => c.FechaHora).ToListAsync());
    }

    public IActionResult AgendarCita()
    {
        CargarListas();
        return View(new Cita { FechaHora = DateTime.Today.AddDays(1).AddHours(9) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AgendarCita(Cita cita)
    {
        await ValidarCita(cita);

        if (ModelState.IsValid)
        {
            _context.Add(cita);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        CargarListas(cita);
        return View(cita);
    }

    public async Task<IActionResult> EditarCita(int id)
    {
        var cita = await _context.Citas.FindAsync(id);
        if (cita == null) return NotFound();
        if (cita.Estado is EstadoCita.Cancelada or EstadoCita.Atendida)
        {
            TempData["Error"] = "No se puede modificar una cita cancelada o atendida.";
            return RedirectToAction(nameof(Index));
        }

        CargarListas(cita);
        return View(cita);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarCita(int id, Cita cita)
    {
        if (id != cita.Id) return NotFound();

        var citaExistente = await _context.Citas.FindAsync(id);
        if (citaExistente == null) return NotFound();
        if (citaExistente.Estado is EstadoCita.Cancelada or EstadoCita.Atendida)
        {
            TempData["Error"] = "No se puede modificar una cita cancelada o atendida.";
            return RedirectToAction(nameof(Index));
        }

        await ValidarCita(cita, id);
        if (!ModelState.IsValid)
        {
            CargarListas(cita);
            return View(cita);
        }

        citaExistente.MascotaId = cita.MascotaId;
        citaExistente.VeterinarioId = cita.VeterinarioId;
        citaExistente.FechaHora = cita.FechaHora;
        citaExistente.Motivo = cita.Motivo;
        await _context.SaveChangesAsync();
        TempData["Exito"] = "La cita se modificó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, EstadoCita estado)
    {
        var cita = await _context.Citas.FindAsync(id);
        if (cita == null) return NotFound();
        cita.Estado = estado;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidarCita(Cita cita, int? citaId = null)
    {
        if (cita.FechaHora <= DateTime.Now)
            ModelState.AddModelError(nameof(cita.FechaHora), "La fecha y hora deben ser futuras.");

        if (!await _context.Mascotas.AnyAsync(m => m.Id == cita.MascotaId))
            ModelState.AddModelError(nameof(cita.MascotaId), "Seleccione una mascota válida.");

        if (!await _context.Veterinarios.AnyAsync(v => v.Id == cita.VeterinarioId && v.Activo))
            ModelState.AddModelError(nameof(cita.VeterinarioId), "Seleccione un veterinario activo válido.");

        var inicio = cita.FechaHora.AddMinutes(-30);
        var fin = cita.FechaHora.AddMinutes(30);
        var ocupado = await _context.Citas.AnyAsync(c =>
            c.VeterinarioId == cita.VeterinarioId &&
            c.Id != citaId &&
            c.Estado != EstadoCita.Cancelada &&
            c.FechaHora > inicio && c.FechaHora < fin);

        if (ocupado)
            ModelState.AddModelError(nameof(cita.FechaHora),
                "El veterinario ya tiene una cita dentro de los 30 minutos de este horario.");
    }

    private void CargarListas(Cita? c = null)
    {
        ViewBag.MascotaId = new SelectList(
            _context.Mascotas.Include(m => m.Cliente)
                .Select(m => new { m.Id, Texto = m.Nombre + " (" + m.Cliente!.Nombre + ")" }),
            "Id", "Texto", c?.MascotaId);
        ViewBag.VeterinarioId = new SelectList(
            _context.Veterinarios.Where(v => v.Activo), "Id", "Nombre", c?.VeterinarioId);
    }
}
