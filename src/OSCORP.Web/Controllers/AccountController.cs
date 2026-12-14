using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OSCORP.Web.Data;
using OSCORP.Web.Models;
using OSCORP.Web.Services;
using OSCORP.Web.ViewModels;

namespace OSCORP.Web.Controllers;

public class AccountController(OscorpDbContext db, PasswordService passwords) : Controller
{
    [AllowAnonymous]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Administrador")) return RedirectToAction("Index", "Admin");
            if (User.IsInRole("Doctor")) return RedirectToAction("Index", "Doctor");
            if (User.IsInRole("Paciente")) return RedirectToAction("Index", "Appointments");
        }
        return View();
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        // The database column is still named "correo" for compatibility,
        // but patient accounts use it as a local username, not an email.
        var usuario = model.Usuario.Trim().ToLowerInvariant();
        var user = await db.Usuarios.SingleOrDefaultAsync(u => u.Correo.ToLower() == usuario);
        if (user is null || !passwords.Verify(user.Contrasena, model.Contrasena, out var upgrade))
        {
            ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
            return View(model);
        }

        if (upgrade)
        {
            user.Contrasena = passwords.Hash(model.Contrasena);
            await db.SaveChangesAsync();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.IdUsuario.ToString()),
            new(ClaimTypes.Name, user.Nombre),
            new(ClaimTypes.Role, user.TipoUsuario)
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        return user.TipoUsuario switch
        {
            "Administrador" => RedirectToAction("Index", "Admin"),
            "Doctor" => RedirectToAction("Index", "Doctor"),
            _ => RedirectToAction("Index", "Appointments")
        };
    }

    [AllowAnonymous]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Login)) : View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true) return Forbid();
        if (!ModelState.IsValid) return View(model);

        var usuario = model.Usuario.Trim().ToLowerInvariant();
        if (await db.Usuarios.AnyAsync(u => u.Correo.ToLower() == usuario))
        {
            ModelState.AddModelError(nameof(model.Usuario), "Ese nombre de usuario ya está en uso. Elige otro.");
            return View(model);
        }

        // Create the login account and its patient profile as one transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var user = new Usuario
            {
                Nombre = model.Nombre.Trim(),
                // Reuse the existing unique column to avoid a destructive DB migration.
                Correo = usuario,
                Contrasena = passwords.Hash(model.Contrasena),
                TipoUsuario = "Paciente"
            };

            db.Usuarios.Add(user);
            await db.SaveChangesAsync();

            db.Pacientes.Add(new Paciente { IdPaciente = user.IdUsuario });
            await db.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(nameof(model.Usuario),
                "No se pudo crear la cuenta. Comprueba que el usuario no esté registrado e inténtalo otra vez.");
            return View(model);
        }

        TempData["Mensaje"] = "Paciente registrado correctamente. Ya puedes iniciar sesión con tu usuario y contraseña.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
