using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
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

        if (User.IsInRole("Veterinario"))
        {
            var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            query = query.Where(c => c.Veterinario!.UsuarioId == usuarioId);
        }
        else if (User.IsInRole("Cliente"))
        {
            var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            query = query.Where(c => c.Mascota!.Cliente!.UsuarioId == usuarioId);
        }
        else
        {
            return RedirectToAction("Index", "Directorio");
        }

        if (fecha.HasValue)
            query = query.Where(c => c.FechaHora.Date == fecha.Value.Date);
        if (veterinarioId.HasValue)
            query = query.Where(c => c.VeterinarioId == veterinarioId);
        if (estado.HasValue)
            query = query.Where(c => c.Estado == estado.Value);

        ViewBag.Veterinarios = new SelectList(
            _context.Veterinarios.Where(v => v.Activo), "Id", "Nombre", veterinarioId);
        ViewBag.EstadoSeleccionado = estado?.ToString() ?? "";

        return View(await query.OrderBy(c => c.FechaHora).ToListAsync());
    }

    [Authorize(Roles = "Cliente")]
    public IActionResult AgendarCita(int? veterinarioId)
    {
        if (!veterinarioId.HasValue || veterinarioId.Value <= 0)
            return RedirectToAction("Index", "Directorio");
        var cita = new Cita { VeterinarioId = veterinarioId ?? 0, FechaHora = DateTime.Today.AddDays(1).AddHours(9) };
        CargarListas(cita);
        return View(cita);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Cliente")]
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

    [Authorize(Roles = "Veterinario")]
    public async Task<IActionResult> AgendarParaCliente()
    {
        var vet = await VeterinarioActual();
        if (vet is null) return NotFound();
        ViewBag.Veterinario = vet.Nombre;
        return View(new AgendarCitaVeterinarioViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Veterinario")]
    public async Task<IActionResult> AgendarParaCliente(AgendarCitaVeterinarioViewModel modelo)
    {
        var vet = await VeterinarioActual();
        if (vet is null) return NotFound();
        ViewBag.Veterinario = vet.Nombre;
        await ValidarDisponibilidad(vet.Id, modelo.FechaHora);
        if (!ModelState.IsValid) return View(modelo);

        var cliente = await _context.Clientes.FirstOrDefaultAsync(c =>
            c.Correo != null && modelo.ClienteCorreo != null && c.Correo == modelo.ClienteCorreo);
        if (cliente is null)
        {
            cliente = new Cliente { Nombre = modelo.ClienteNombre, Telefono = modelo.ClienteTelefono, Correo = modelo.ClienteCorreo };
            _context.Clientes.Add(cliente);
        }
        else
        {
            cliente.Nombre = modelo.ClienteNombre;
            cliente.Telefono = modelo.ClienteTelefono;
        }

        var mascota = new Mascota { Nombre = modelo.MascotaNombre, Especie = modelo.MascotaEspecie, Raza = modelo.MascotaRaza, Cliente = cliente };
        _context.Mascotas.Add(mascota);
        _context.Citas.Add(new Cita { Mascota = mascota, VeterinarioId = vet.Id, FechaHora = modelo.FechaHora, Motivo = modelo.Motivo, Estado = EstadoCita.Confirmada });
        await _context.SaveChangesAsync();
        TempData["Exito"] = "La cita del cliente se registró y quedó confirmada.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> EditarCita(int id)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var cita = await _context.Citas
            .Include(c => c.Mascota).ThenInclude(m => m!.Cliente)
            .SingleOrDefaultAsync(c => c.Id == id && c.Mascota!.Cliente!.UsuarioId == usuarioId);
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
    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> EditarCita(int id, Cita cita)
    {
        if (id != cita.Id) return NotFound();

        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var citaExistente = await _context.Citas
            .Include(c => c.Mascota).ThenInclude(m => m!.Cliente)
            .SingleOrDefaultAsync(c => c.Id == id && c.Mascota!.Cliente!.UsuarioId == usuarioId);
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
        // Cualquier cambio del cliente requiere que el veterinario vuelva a revisar la cita.
        citaExistente.Estado = EstadoCita.Pendiente;
        await _context.SaveChangesAsync();
        TempData["Exito"] = "La cita se modificó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Veterinario"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, EstadoCita estado)
    {
        var cita = await _context.Citas.FindAsync(id);
        if (cita == null) return NotFound();
        cita.Estado = estado;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Cliente"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var cita = await _context.Citas.Include(c => c.Mascota).ThenInclude(m => m!.Cliente)
            .SingleOrDefaultAsync(c => c.Id == id && c.Mascota!.Cliente!.UsuarioId == usuarioId);
        if (cita is null) return NotFound();
        if (cita.Estado is EstadoCita.Atendida or EstadoCita.Cancelada)
            return RedirectToAction(nameof(Index));
        if (cita.FechaHora.Date <= DateTime.Today)
        {
            TempData["Error"] = "Solo puede cancelar una cita con al menos un día de anticipación. Para citas del mismo día debe hacerlo el veterinario.";
            return RedirectToAction(nameof(Index));
        }
        cita.Estado = EstadoCita.Cancelada;
        await _context.SaveChangesAsync();
        TempData["Exito"] = "La cita fue cancelada.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidarCita(Cita cita, int? citaId = null)
    {
        if (cita.FechaHora <= DateTime.Now)
            ModelState.AddModelError(nameof(cita.FechaHora), "La fecha y hora deben ser futuras.");

        var usuarioId = User.IsInRole("Cliente") ? int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!) : 0;
        if (!await _context.Mascotas.AnyAsync(m => m.Id == cita.MascotaId && m.Cliente!.UsuarioId == usuarioId))
            ModelState.AddModelError(nameof(cita.MascotaId), "Seleccione una mascota válida.");

        if (!await _context.Veterinarios.AnyAsync(v => v.Id == cita.VeterinarioId && v.Activo))
            ModelState.AddModelError(nameof(cita.VeterinarioId), "Seleccione un veterinario activo válido.");

        await ValidarDisponibilidad(cita.VeterinarioId, cita.FechaHora, citaId);
    }

    private async Task ValidarDisponibilidad(int veterinarioId, DateTime fechaHora, int? citaId = null)
    {
        var inicio = fechaHora.AddMinutes(-30);
        var fin = fechaHora.AddMinutes(30);
        var ocupado = await _context.Citas.AnyAsync(c => c.VeterinarioId == veterinarioId && c.Id != citaId && c.Estado != EstadoCita.Cancelada && c.FechaHora > inicio && c.FechaHora < fin);
        if (ocupado) ModelState.AddModelError(nameof(fechaHora), "El veterinario ya tiene una cita dentro de los 30 minutos de este horario.");
        var dia = (DiaSemana)(fechaHora.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fechaHora.DayOfWeek);
        var horario = await _context.HorariosVeterinarios.FirstOrDefaultAsync(h => h.VeterinarioId == veterinarioId && h.Dia == dia && h.Activo);
        if (horario is null || fechaHora.TimeOfDay < horario.HoraInicio || fechaHora.TimeOfDay > horario.HoraFin)
            ModelState.AddModelError(nameof(AgendarCitaVeterinarioViewModel.FechaHora), "La fecha y hora no están dentro del horario de atención del veterinario.");
    }

    private async Task<Veterinario?> VeterinarioActual()
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return await _context.Veterinarios.SingleOrDefaultAsync(v => v.UsuarioId == usuarioId && v.Activo);
    }

    private void CargarListas(Cita? c = null)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        ViewBag.MascotaId = new SelectList(
            _context.Mascotas.Include(m => m.Cliente)
                .Where(m => m.Cliente!.UsuarioId == usuarioId)
                .Select(m => new { m.Id, Texto = m.Nombre + " (" + m.Cliente!.Nombre + ")" }),
            "Id", "Texto", c?.MascotaId);
        ViewBag.VeterinarioId = new SelectList(
            _context.Veterinarios.Where(v => v.Activo), "Id", "Nombre", c?.VeterinarioId);
        if (c?.VeterinarioId > 0)
        {
            ViewBag.VeterinarioSeleccionado = _context.Veterinarios.FirstOrDefault(v => v.Id == c.VeterinarioId)?.Nombre;
            ViewBag.HorariosSeleccionados = _context.HorariosVeterinarios
                .Where(h => h.VeterinarioId == c.VeterinarioId && h.Activo)
                .OrderBy(h => h.Dia).ToList();
        }
    }
}


