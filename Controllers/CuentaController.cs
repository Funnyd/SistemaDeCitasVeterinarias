using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Data;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Controllers;

public class CuentaController(ContextoClinica context) : Controller
{
    private readonly PasswordHasher<Usuario> hasher = new();

    [HttpGet]
    public IActionResult RegistrarCliente() => View(new RegistroClienteViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarCliente(RegistroClienteViewModel datos)
    {
        if (!ModelState.IsValid) return View(datos);
        if (await context.Usuarios.AnyAsync(u => u.Correo == datos.Correo.Trim().ToLower()))
        {
            ModelState.AddModelError(nameof(datos.Correo), "Ya existe una cuenta con ese correo.");
            return View(datos);
        }
        var usuario = new Usuario { NombreCompleto = datos.Nombre.Trim(), Correo = datos.Correo.Trim().ToLower(), Rol = "Cliente", Activo = false };
        usuario.PasswordHash = hasher.HashPassword(usuario, datos.Password);
        var cliente = new Cliente { Nombre = datos.Nombre.Trim(), Telefono = datos.Telefono.Trim(), Correo = usuario.Correo, Usuario = usuario };
        context.Clientes.Add(cliente);
        await context.SaveChangesAsync();
        TempData["Aviso"] = "Su cuenta fue registrada y quedó pendiente de aprobación por un administrador.";
        return RedirectToAction(nameof(IniciarSesion));
    }

    [HttpGet]
    public async Task<IActionResult> RegistrarVeterinario()
    {
        await CargarProvincias();
        return View(new RegistroVeterinarioViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarVeterinario(RegistroVeterinarioViewModel datos)
    {
        if (!ModelState.IsValid) { await CargarProvincias(); return View(datos); }
        if (await context.Usuarios.AnyAsync(u => u.Correo == datos.Correo.Trim().ToLower()))
        {
            ModelState.AddModelError(nameof(datos.Correo), "Ya existe una cuenta con ese correo.");
            await CargarProvincias(); return View(datos);
        }
        var usuario = new Usuario { NombreCompleto = datos.Nombre.Trim(), Correo = datos.Correo.Trim().ToLower(), Rol = "Veterinario", Activo = false };
        usuario.PasswordHash = hasher.HashPassword(usuario, datos.Password);
        context.Veterinarios.Add(new Veterinario { Nombre = datos.Nombre.Trim(), Especialidad = datos.Especialidad.Trim(), ProvinciaId = datos.ProvinciaId, Direccion = datos.Direccion?.Trim(), TelefonoContacto = datos.Telefono.Trim(), Informacion = datos.Informacion?.Trim(), Activo = false, Usuario = usuario });
        await context.SaveChangesAsync();
        TempData["Aviso"] = "Su perfil fue registrado y quedó pendiente de verificación por un administrador.";
        return RedirectToAction(nameof(IniciarSesion));
    }

    [HttpGet]
    public IActionResult IniciarSesion(string? retorno = null) => View(new IniciarSesionViewModel { Retorno = retorno });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> IniciarSesion(IniciarSesionViewModel datos)
    {
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.Correo == datos.Correo.Trim().ToLower() && u.Activo);
        if (usuario is null || hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, datos.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Correo o contraseña incorrectos.");
            return View(datos);
        }
        await IniciarSesion(usuario);
        return LocalRedirect(string.IsNullOrWhiteSpace(datos.Retorno) ? (usuario.Rol == "Administrador" ? "/Admin/Index" : usuario.Rol == "Veterinario" ? "/Horarios/Index" : "/Citas") : datos.Retorno);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSesion() { await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); return RedirectToAction("Index", "Citas"); }

    public IActionResult AccesoDenegado() => Content("No tiene permisos para acceder a esta sección.");

    private async Task IniciarSesion(Usuario u)
    {
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.NombreCompleto), new Claim(ClaimTypes.Email, u.Correo), new Claim(ClaimTypes.Role, u.Rol) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }

    private async Task CargarProvincias() => ViewBag.Provincias = new SelectList(await context.Provincias.OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre");
}
