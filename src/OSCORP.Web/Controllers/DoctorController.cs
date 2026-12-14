using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OSCORP.Web.Data;
using OSCORP.Web.Models;
using OSCORP.Web.ViewModels;

namespace OSCORP.Web.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorController(OscorpDbContext db) : Controller
{
    private int DoctorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var doctorId = DoctorId;
        var citas = await db.CitasMedicas
            .Include(c => c.Paciente)!.ThenInclude(p => p!.Usuario)
            .Include(c => c.Horario)
            .Where(c => c.Horario!.IdDoctor == doctorId)
            .OrderBy(c => c.Fecha).ThenBy(c => c.Hora)
            .ToListAsync();

        ViewBag.Horarios = await db.Horarios
            .Where(h => h.IdDoctor == doctorId)
            .OrderBy(h => h.Fecha).ThenBy(h => h.HoraInicio)
            .ToListAsync();
        return View(citas);
    }

    [HttpGet]
    public IActionResult CreateSchedule() => View(new DoctorScheduleViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSchedule(DoctorScheduleViewModel model)
    {
        if (model.Fecha.Date.Add(model.HoraInicio) <= DateTime.Now)
            ModelState.AddModelError(nameof(model.Fecha), "El horario debe estar en el futuro.");
        if (model.HoraFin <= model.HoraInicio)
            ModelState.AddModelError(nameof(model.HoraFin), "La hora final debe ser posterior a la inicial.");

        var overlaps = await db.Horarios.AnyAsync(h =>
            h.IdDoctor == DoctorId && h.Fecha == model.Fecha.Date &&
            h.Estado != "Cancelado" && model.HoraInicio < h.HoraFin && model.HoraFin > h.HoraInicio);
        if (overlaps)
            ModelState.AddModelError("", "Este horario se cruza con otro horario tuyo.");

        if (!ModelState.IsValid) return View(model);

        db.Horarios.Add(new Horario
        {
            IdDoctor = DoctorId,
            Fecha = model.Fecha.Date,
            HoraInicio = model.HoraInicio,
            HoraFin = model.HoraFin,
            Estado = "Disponible"
        });
        await db.SaveChangesAsync();
        TempData["Mensaje"] = "Tu horario libre quedó publicado para los pacientes.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ClinicalNotes(int id)
    {
        var appointment = await FindAppointment(id);
        if (appointment is null) return NotFound();

        ViewBag.AppointmentId = id;
        return View(new ClinicalNotesViewModel
        {
            Antecedentes = appointment.AntecedentesRegistrados,
            Medicamentos = appointment.MedicamentosRegistrados
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClinicalNotes(int id, ClinicalNotesViewModel model)
    {
        var appointment = await FindAppointment(id);
        if (appointment is null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.AppointmentId = id;
            return View(model);
        }

        appointment.AntecedentesRegistrados = model.Antecedentes?.Trim();
        appointment.MedicamentosRegistrados = model.Medicamentos?.Trim();
        await db.SaveChangesAsync();
        TempData["Mensaje"] = "Notas de la cita guardadas.";
        return RedirectToAction(nameof(Index));
    }

    private Task<CitaMedica?> FindAppointment(int id) =>
        db.CitasMedicas.SingleOrDefaultAsync(c => c.IdCita == id && c.Horario!.IdDoctor == DoctorId);
}
