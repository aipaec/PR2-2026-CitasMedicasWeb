using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OSCORP.Web.Data;
using OSCORP.Web.Models;
using OSCORP.Web.ViewModels;
using OSCORP.Web.Services;

namespace OSCORP.Web.Controllers;

[Authorize(Roles = "Administrador")]
public class AdminController(OscorpDbContext db, PasswordService passwords) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Pacientes = await db.Pacientes.CountAsync();
        ViewBag.Doctores = await db.Doctores.CountAsync(d => d.Aprobado);
        ViewBag.Solicitudes = await db.Doctores.Where(d => !d.Aprobado)
            .Include(d => d.Usuario).Include(d => d.Especialidad)
            .OrderBy(d => d.Usuario!.Nombre).ToListAsync();
        ViewBag.Citas = await db.CitasMedicas.CountAsync();
        ViewBag.Horarios = await db.Horarios.CountAsync();
        return View();
    }

    public async Task<IActionResult> Schedules()
    {
        var schedules = await db.Horarios.Include(h => h.Doctor)!.ThenInclude(d => d!.Usuario)
            .OrderBy(h => h.Fecha).ThenBy(h => h.HoraInicio).ToListAsync();
        return View(schedules);
    }

    [HttpGet]
    public async Task<IActionResult> CreateSchedule()
    {
        await LoadDoctors();
        return View(new ScheduleViewModel { Fecha = DateTime.Today.AddDays(1) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSchedule(ScheduleViewModel model)
    {
        if (model.Fecha.Date.Add(model.HoraInicio) <= DateTime.Now)
            ModelState.AddModelError(nameof(model.Fecha), "El horario debe estar en una fecha y hora futuras.");
        if (model.HoraFin <= model.HoraInicio)
            ModelState.AddModelError(nameof(model.HoraFin), "La hora final debe ser posterior a la hora inicial.");

        var doctorExists = await db.Doctores.AnyAsync(d => d.IdDoctor == model.IdDoctor && d.Aprobado);
        if (!doctorExists)
            ModelState.AddModelError(nameof(model.IdDoctor), "Selecciona un doctor válido.");

        var overlaps = await db.Horarios.AnyAsync(h =>
            h.IdDoctor == model.IdDoctor &&
            h.Fecha == model.Fecha.Date &&
            h.Estado != "Cancelado" &&
            model.HoraInicio < h.HoraFin &&
            model.HoraFin > h.HoraInicio);
        if (overlaps)
            ModelState.AddModelError("", "El horario se cruza con otro horario del doctor.");

        if (!ModelState.IsValid)
        {
            await LoadDoctors();
            return View(model);
        }

        db.Horarios.Add(new Horario
        {
            IdDoctor = model.IdDoctor,
            Fecha = model.Fecha.Date,
            HoraInicio = model.HoraInicio,
            HoraFin = model.HoraFin,
            Estado = "Disponible"
        });
        await db.SaveChangesAsync();
        TempData["Mensaje"] = "Horario creado correctamente.";
        return RedirectToAction(nameof(Schedules));
    }

    [HttpGet]
    public async Task<IActionResult> CreateDoctor()
    {
        await LoadSpecialities();
        return View(new CreateDoctorViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDoctor(CreateDoctorViewModel model)
    {
        var usuario = (model.Usuario ?? string.Empty).Trim().ToLowerInvariant();

        if (ModelState.IsValid && await db.Usuarios.AnyAsync(u => u.Correo.ToLower() == usuario))
            ModelState.AddModelError(nameof(model.Usuario), "Ese nombre de usuario ya está registrado.");

        var especialidadExiste = await db.Especialidades.AnyAsync(e => e.IdEspecialidad == model.IdEspecialidad);
        if (!especialidadExiste)
            ModelState.AddModelError(nameof(model.IdEspecialidad), "Selecciona una especialidad existente.");

        if (!ModelState.IsValid)
        {
            await LoadSpecialities();
            return View(model);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var user = new Usuario
            {
                Nombre = model.Nombre.Trim(),
                Correo = usuario,
                Contrasena = passwords.Hash(model.Contrasena),
                TipoUsuario = "Doctor"
            };

            db.Usuarios.Add(user);
            await db.SaveChangesAsync();

            db.Doctores.Add(new Doctor
            {
                IdDoctor = user.IdUsuario,
                IdEspecialidad = model.IdEspecialidad
            });
            await db.SaveChangesAsync();

            await transaction.CommitAsync();
            TempData["Mensaje"] = "Médico registrado correctamente. Ya puede iniciar sesión con su usuario y contraseña inicial.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "No se pudo crear el médico. Comprueba que el usuario no esté registrado y que la especialidad siga disponible.");
            await LoadSpecialities();
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Doctors() =>
        View(await db.Doctores.Include(d => d.Usuario).Include(d => d.Especialidad)
            .OrderBy(d => d.Usuario!.Nombre).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> EditDoctor(int id)
    {
        var doctor = await db.Doctores.Include(d => d.Usuario)
            .SingleOrDefaultAsync(d => d.IdDoctor == id);
        if (doctor?.Usuario is null) return NotFound();

        ViewBag.DoctorId = id;
        await LoadSpecialities();
        return View(new EditDoctorViewModel
        {
            Nombre = doctor.Usuario.Nombre,
            IdEspecialidad = doctor.IdEspecialidad
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDoctor(int id, EditDoctorViewModel model)
    {
        var doctor = await db.Doctores.Include(d => d.Usuario)
            .SingleOrDefaultAsync(d => d.IdDoctor == id);
        if (doctor?.Usuario is null) return NotFound();

        if (ModelState.IsValid && !await db.Especialidades.AnyAsync(e => e.IdEspecialidad == model.IdEspecialidad))
            ModelState.AddModelError(nameof(model.IdEspecialidad), "Selecciona una especialidad existente.");

        if (!ModelState.IsValid)
        {
            ViewBag.DoctorId = id;
            await LoadSpecialities();
            return View(model);
        }

        doctor.Usuario.Nombre = model.Nombre.Trim();
        doctor.IdEspecialidad = model.IdEspecialidad;
        await db.SaveChangesAsync();
        TempData["Mensaje"] = "Datos del médico actualizados.";
        return RedirectToAction(nameof(Doctors));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveDoctor(int id)
    {
        var doctor = await db.Doctores.FindAsync(id);
        if (doctor is null) return NotFound();
        doctor.Aprobado = true;
        await db.SaveChangesAsync();
        TempData["Mensaje"] = "Cuenta médica habilitada.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadSpecialities()
    {
        var specialities = await db.Especialidades.OrderBy(e => e.Nombre).ToListAsync();
        ViewBag.Especialidades = specialities
            .Select(e => new SelectListItem(e.Nombre, e.IdEspecialidad.ToString()))
            .ToList();
    }

    private async Task LoadDoctors()
    {
        var doctors = await db.Doctores.Where(d => d.Aprobado).Include(d => d.Usuario)
            .OrderBy(d => d.Usuario!.Nombre).ToListAsync();
        ViewBag.Doctores = doctors.Select(d => new SelectListItem(d.Usuario?.Nombre ?? $"Doctor {d.IdDoctor}", d.IdDoctor.ToString())).ToList();
    }
}
