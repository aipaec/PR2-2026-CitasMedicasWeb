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

public class AccountController(OscorpDbContext db, PasswordService passwords, ILogger<AccountController> logger) : Controller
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

        if (user.TipoUsuario == "Doctor" &&
            !await db.Doctores.AnyAsync(d => d.IdDoctor == user.IdUsuario && d.Aprobado))
        {
            ModelState.AddModelError("", "Tu cuenta médica todavía no está habilitada por administración.");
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
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Error al guardar el registro de paciente.");
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "No se pudo guardar la cuenta. Si el problema continúa, contacta con administración.");
            return View(model);
        }

        TempData["Mensaje"] = "Paciente registrado correctamente. Ya puedes iniciar sesión con tu usuario y contraseña.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> RegisterDoctor()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Login));
        await LoadSpecialities();
        return View(new CreateDoctorViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterDoctor(CreateDoctorViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true) return Forbid();

        if (ModelState.IsValid)
        {
            var username = model.Usuario.Trim().ToLowerInvariant();
            if (await db.Usuarios.AnyAsync(u => u.Correo.ToLower() == username))
                ModelState.AddModelError(nameof(model.Usuario), "Ese usuario ya está registrado.");
            if (!await db.Especialidades.AnyAsync(e => e.IdEspecialidad == model.IdEspecialidad))
                ModelState.AddModelError(nameof(model.IdEspecialidad), "Selecciona una especialidad válida.");

            if (ModelState.IsValid)
            {
                db.Doctores.Add(new Doctor
                {
                    IdEspecialidad = model.IdEspecialidad,
                    Aprobado = false,
                    Usuario = new Usuario
                    {
                        Nombre = model.Nombre.Trim(),
                        Correo = username,
                        Contrasena = passwords.Hash(model.Contrasena),
                        TipoUsuario = "Doctor"
                    }
                });

                try
                {
                    await db.SaveChangesAsync();
                    TempData["Mensaje"] = "Solicitud enviada. Podrás ingresar cuando administración apruebe tu cuenta.";
                    return RedirectToAction(nameof(Login));
                }
                catch (DbUpdateException exception)
                {
                    logger.LogError(exception, "Error al guardar el registro de médico.");
                    ModelState.AddModelError("", "No se pudo guardar la solicitud. Revisa tus datos e inténtalo de nuevo.");
                }
            }
        }

        await LoadSpecialities();
        return View(model);
    }

    private async Task LoadSpecialities()
    {
        ViewBag.Especialidades = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            await db.Especialidades.OrderBy(e => e.Nombre).ToListAsync(), "IdEspecialidad", "Nombre");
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
