using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Controllers;

[Authorize(Roles = "Veterinario")]
public class HorariosController(ContextoClinica context) : Controller
{
    public async Task<IActionResult> Perfil()
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var vet = await context.Veterinarios.Include(v => v.Usuario).SingleOrDefaultAsync(v => v.UsuarioId == usuarioId);
        if (vet is null) return NotFound();
        ViewBag.Provincias = new SelectList(await context.Provincias.OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre", vet.ProvinciaId);
        return View(vet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Perfil(Veterinario datos)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var vet = await context.Veterinarios.Include(v => v.Usuario).SingleOrDefaultAsync(v => v.UsuarioId == usuarioId);
        if (vet is null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.Provincias = new SelectList(await context.Provincias.OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre", datos.ProvinciaId);
            return View(datos);
        }
        vet.Nombre = datos.Nombre;
        vet.Especialidad = datos.Especialidad;
        vet.ProvinciaId = datos.ProvinciaId;
        vet.Direccion = datos.Direccion;
        vet.TelefonoContacto = datos.TelefonoContacto;
        vet.Informacion = datos.Informacion;
        if (vet.Usuario is not null) vet.Usuario.NombreCompleto = datos.Nombre;
        await context.SaveChangesAsync();
        TempData["Mensaje"] = "Perfil actualizado correctamente.";
        return RedirectToAction(nameof(Perfil));
    }

    public async Task<IActionResult> Index()
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var vet = await context.Veterinarios.Include(v => v.Horarios).SingleOrDefaultAsync(v => v.UsuarioId == usuarioId);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(DiaSemana dia, TimeSpan horaInicio, TimeSpan horaFin)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var vet = await context.Veterinarios.SingleOrDefaultAsync(v => v.UsuarioId == usuarioId);
        if (vet is null) return NotFound();
        if (horaFin <= horaInicio) { TempData["Error"] = "La hora final debe ser posterior a la hora inicial."; return RedirectToAction(nameof(Index)); }
        var horario = await context.HorariosVeterinarios.FirstOrDefaultAsync(h => h.VeterinarioId == vet.Id && h.Dia == dia);
        if (horario is null) context.HorariosVeterinarios.Add(new HorarioVeterinario { VeterinarioId = vet.Id, Dia = dia, HoraInicio = horaInicio, HoraFin = horaFin });
        else { horario.HoraInicio = horaInicio; horario.HoraFin = horaFin; horario.Activo = true; }
        await context.SaveChangesAsync();
        TempData["Mensaje"] = "Horario actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var horario = await context.HorariosVeterinarios.Include(h => h.Veterinario).SingleOrDefaultAsync(h => h.Id == id && h.Veterinario!.UsuarioId == usuarioId);
        if (horario is not null) { context.HorariosVeterinarios.Remove(horario); await context.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
}
