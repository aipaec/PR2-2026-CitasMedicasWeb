using Microsoft.EntityFrameworkCore;
using OSCORP.Web.Data;
using OSCORP.Web.Models;

namespace OSCORP.Web.Services;

public class AppointmentService(OscorpDbContext db)
{
    public async Task<(bool Ok, string Message, int? AppointmentId)> ReserveAsync(
        int patientId, int scheduleId, string reason, string? symptoms, string? allergies, string? currentMedication)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        try
        {

        var schedule = await db.Horarios
            .FirstOrDefaultAsync(h => h.IdHorario == scheduleId && h.Doctor!.Aprobado);

        if (schedule is null || schedule.Estado != "Disponible" || schedule.Fecha.Date.Add(schedule.HoraInicio) <= DateTime.Now)
            {
                await transaction.RollbackAsync();
                return (false, "Ese horario ya no está disponible. Selecciona otro.", null);
            }

        var alreadyReserved = await db.CitasMedicas.AnyAsync(c => c.IdHorario == scheduleId);
        if (alreadyReserved)
        {
            await transaction.RollbackAsync();
            return (false, "Ese horario ya está ocupado. Selecciona otro.", null);
        }

        schedule.Estado = "Ocupado";
        var appointment = new CitaMedica
        {
            IdPaciente = patientId,
            IdHorario = schedule.IdHorario,
            Fecha = schedule.Fecha.Date,
            Hora = schedule.HoraInicio,
            MotivoConsulta = reason.Trim(),
            Sintomas = symptoms?.Trim(),
            Alergias = allergies?.Trim(),
            MedicamentosActuales = currentMedication?.Trim(),
            Estado = "Pendiente"
        };

        db.CitasMedicas.Add(appointment);
        await db.SaveChangesAsync();

        db.Comprobantes.Add(new Comprobante
        {
            IdCita = appointment.IdCita,
            FechaEmision = DateTime.Now,
            Tipo = "Recibo",
            Monto = 0m
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return (true, "La cita fue reservada correctamente.", appointment.IdCita);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return (false, "No se pudo completar la reserva porque el horario pudo ser reservado por otra persona. Actualiza la página.", null);
        }
    }
}
