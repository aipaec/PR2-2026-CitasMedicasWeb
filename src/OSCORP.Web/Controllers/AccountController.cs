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
    public IActionResult Login() => View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        // Use the same normalization applied during registration.
        var correo = model.Correo.Trim().ToLowerInvariant();
        var user = await db.Usuarios.SingleOrDefaultAsync(u => u.Correo == correo);
        if (user is null || !passwords.Verify(user.Contrasena, model.Contrasena, out var upgrade))
        {
            ModelState.AddModelError("", "Correo o contraseña incorrectos.");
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
            new(ClaimTypes.Email, user.Correo),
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
    public IActionResult Register() => View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var correo = model.Correo.Trim().ToLowerInvariant();
        if (await db.Usuarios.AnyAsync(u => u.Correo == correo))
        {
            ModelState.AddModelError(nameof(model.Correo), "Ese correo ya está registrado.");
            return View(model);
        }

        // User and patient profile must be created together; never leave an
        // account without its required patient record if the second insert fails.
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var user = new Usuario
            {
                Nombre = model.Nombre.Trim(),
                Correo = correo,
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
            ModelState.AddModelError(nameof(model.Correo),
                "No se pudo crear la cuenta. Verifica que el correo no esté registrado e inténtalo nuevamente.");
            return View(model);
        }

        TempData["Mensaje"] = "Cuenta creada. Ahora puedes iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
