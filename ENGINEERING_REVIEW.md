# Engineering Review — OSCORP Medical (Proyecto Semestral)

**Fecha:** 30/11/2026  
**Repositorio:** `https://github.com/aipaec/PR2-2026-CitasMedicasWeb`  
**Modalidad:** Trabajo Grupal  
**Integrantes:**
* **Julio Lara Laura** (Programador principal)
* **Yury Sebastián Vasquez Torrico** (Desarrollador Web de interfaz)
* **Jhoel Ricardo Pita Silva** (Desarrollador Backend y encargado de Base de Datos)

---

## MISIÓN 01 — Technical Assessment

Revisión del código fuente de OSCORP Medical en `src/OSCORP.Web/`. La aplicación utiliza ASP.NET Core MVC con .NET 8 y Entity Framework Core.

### 1. Lógica de programación

En `ReserveAsync`, las condiciones comprueban que el horario exista, esté disponible y corresponda a hoy o a una fecha futura. La variable booleana `alreadyReserved` indica si ya hay una cita asociada a ese horario. Cada rechazo devuelve un mensaje antes de guardar la cita. [`AppointmentService.cs`](src/OSCORP.Web/Services/AppointmentService.cs#L18-L23)

```csharp
        if (schedule is null || schedule.Estado != "Disponible" || schedule.Fecha.Date < DateTime.Today)
            return (false, "Ese horario ya no está disponible. Selecciona otro.", null);

        var alreadyReserved = await db.CitasMedicas.AnyAsync(c => c.IdHorario == scheduleId);
        if (alreadyReserved)
            return (false, "Ese horario ya está ocupado. Selecciona otro.", null);
```

### 2. Arreglos o colecciones

El método `AvailableSchedules()` consulta el conjunto tipado `db.Horarios`, carga el médico, su usuario y su especialidad, y filtra los horarios disponibles desde hoy. Ordena por fecha y hora de inicio. `ToListAsync()` ejecuta la consulta y devuelve una `List<Horario>`, que el controlador entrega a la vista de reserva mediante `ViewBag.Horarios`. [`AppointmentsController.cs`](src/OSCORP.Web/Controllers/AppointmentsController.cs#L65-L69) [`Book.cshtml`](src/OSCORP.Web/Views/Appointments/Book.cshtml#L1-L2)

```csharp
    private Task<List<Horario>> AvailableSchedules() =>
        db.Horarios.Include(h => h.Doctor)!.ThenInclude(d => d!.Usuario)
            .Include(h => h.Doctor)!.ThenInclude(d => d!.Especialidad)
            .Where(h => h.Estado == "Disponible" && h.Fecha >= DateTime.Today)
            .OrderBy(h => h.Fecha).ThenBy(h => h.HoraInicio).ToListAsync();
```

### 3. Programación orientada a objetos (POO)

`Doctor` modela una entidad mediante propiedades autoimplementadas con acceso público de lectura y escritura. `Usuario` y `Especialidad` son propiedades de navegación que representan asociaciones entre objetos. Entity Framework Core configura una relación uno a uno con `Usuario`, con `IdDoctor` como clave primaria y foránea, y una relación de muchos doctores a una especialidad mediante `IdEspecialidad`. [`Doctor.cs`](src/OSCORP.Web/Models/Doctor.cs#L1-L9) [`OscorpDbContext.cs`](src/OSCORP.Web/Data/OscorpDbContext.cs#L44-L52)

```csharp
namespace OSCORP.Web.Models;

public class Doctor
{
    public int IdDoctor { get; set; }
    public int IdEspecialidad { get; set; }
    public Usuario? Usuario { get; set; }
    public Especialidad? Especialidad { get; set; }
}
```

### 4. Formularios y eventos en ASP.NET Core MVC

La reserva se realiza en un formulario web Razor. Al pulsar **Confirmar reserva**, el navegador envía una solicitud HTTP POST a la acción `Book`. Los Tag Helpers `asp-for` vinculan los campos con `ReservaViewModel` y `asp-validation-for` muestra los errores de cada campo. [`Book.cshtml`](src/OSCORP.Web/Views/Appointments/Book.cshtml#L6-L20)

```cshtml
@model ReservaViewModel
@* Se omite el encabezado de la vista. *@
<form asp-action="Book" method="post">
    <div asp-validation-summary="ModelOnly" class="validation"></div>
    <label asp-for="IdHorario">Horario disponible</label>
    <select asp-for="IdHorario">
        <option value="">-- Selecciona un horario --</option>
        @foreach (var h in horarios) {
            <option value="@h.IdHorario">@h.Doctor?.Usuario?.Nombre · @h.Doctor?.Especialidad?.Nombre · @h.Fecha.ToString("dd/MM/yyyy") · @h.HoraInicio.ToString(@"hh\:mm") - @h.HoraFin.ToString(@"hh\:mm")</option>
        }
    </select>
    <span asp-validation-for="IdHorario" class="validation"></span>
    <label asp-for="MotivoConsulta">Motivo de consulta</label>
    <textarea asp-for="MotivoConsulta" rows="3"></textarea>
    <span asp-validation-for="MotivoConsulta" class="validation"></span>
    <button class="button" type="submit">Confirmar reserva</button>
</form>
```

El controlador carga los horarios al abrir el formulario. En el POST, verifica el token antifalsificación y comprueba `ModelState`. Si la entrada es inválida o el servicio rechaza la reserva, vuelve a mostrar el formulario con los horarios y el error. Si la reserva se confirma, guarda el mensaje en `TempData` y redirige al listado de citas. [`AppointmentsController.cs`](src/OSCORP.Web/Controllers/AppointmentsController.cs#L26-L52)

```csharp
    public async Task<IActionResult> Book()
    {
        ViewBag.Horarios = await AvailableSchedules();
        return View(new ReservaViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(ReservaViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Horarios = await AvailableSchedules();
            return View(model);
        }

        var patientId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await appointments.ReserveAsync(patientId, model.IdHorario, model.MotivoConsulta);
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Message);
            ViewBag.Horarios = await AvailableSchedules();
            return View(model);
        }

        TempData["Mensaje"] = $"{result.Message} Número de cita: {result.AppointmentId}.";
        return RedirectToAction(nameof(Index));
    }
```

### 5. Integración de C# con SQL Server

`Program.cs` registra `OscorpDbContext` con el proveedor de SQL Server y la cadena de conexión `OscorpConnection`. [`Program.cs`](src/OSCORP.Web/Program.cs#L9-L10)

```csharp
builder.Services.AddDbContext<OscorpDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OscorpConnection")));
```

`ReserveAsync` inicia una transacción con aislamiento `Serializable` antes de consultar el horario. Tras validar la disponibilidad, cambia su estado a `Ocupado`, agrega la cita con estado `Pendiente`, guarda ambos cambios con `SaveChangesAsync()` y confirma la transacción. [`AppointmentService.cs`](src/OSCORP.Web/Services/AppointmentService.cs#L12-L38)

```csharp
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        // Se omiten las consultas y validaciones de disponibilidad.
        schedule.Estado = "Ocupado";
        var appointment = new CitaMedica
        {
            IdPaciente = patientId,
            IdHorario = schedule.IdHorario,
            Fecha = schedule.Fecha.Date,
            Hora = schedule.HoraInicio,
            MotivoConsulta = reason.Trim(),
            Estado = "Pendiente"
        };

        db.CitasMedicas.Add(appointment);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
```

---

## MISIÓN 02 — Database Assessment

Revisión de la base de datos relacional **`oscorp_db`** (script ubicado en `database/script_oscorp_db.sql`), diseñada bajo Tercera Forma Normal (3FN):

### Matriz de Operaciones CRUD

| Tabla | Create | Read | Update | Delete | Estado / Observaciones |
| --- | --- | --- | --- | --- | --- |
| **`roles`** | Sí | Sí | N/A | N/A | Catálogo base (Administrador, Doctor, Paciente). |
| **`usuarios`** | Sí | Sí | Sí | Pendiente | Base para autenticación (`CookieAuthentication`) y composición de perfiles. |
| **`pacientes`** | Sí | Sí | Sí | N/A | Vinculada a `usuarios`; no se elimina físicamente por historial clínico. |
| **`medicos` (`Doctor`)** | Sí | Sí | Sí | Pendiente | Asociada a `especialidades` y `usuarios`; requiere borrado lógico. |
| **`especialidades`** | Sí | Sí | Pendiente | Pendiente | Catálogo médico funcional para filtrado en reservas. |
| **`horarios`** | Sí | Sí | Sí | Pendiente | Actualiza su estado a `"Ocupado"` transaccionalmente en `AppointmentService`. |
| **`citas_medicas`** | Sí | Sí | Sí | Sí | Cuenta con restricción física `UNIQUE` en `id_horario` y aislamiento `Serializable`. |
| **`comprobantes`** | Sí | Sí | N/A | N/A | Emisión de Factura o Recibo vinculada a la cita confirmada. |
| **`tratamientos`** | Sí | Sí | Pendiente | N/A | Registro clínico de diagnósticos y recetas asociadas a la cita. |
| **`medicamentos`** | Sí | Sí | Pendiente | Pendiente | Catálogo de fármacos disponibles para prescripción. |
| **`tratamiento_medicamentos`** | Sí | Sí | Pendiente | Pendiente | Tabla intermedia que resuelve la relación N:M entre tratamientos y medicamentos. |

### Principales mejoras pendientes en la Base de Datos

1. **Implementar Borrado Lógico (Soft Delete):** Incorporar un campo de estado (`activo BIT DEFAULT 1`) en las tablas `usuarios`, `medicos` y `pacientes` para desactivar cuentas sin romper el historial de citas y comprobantes pasados.
2. **Integración completa de emisión de comprobantes en la transacción:** Incluir la creación automática del registro en `comprobantes` dentro del mismo bloque `BeginTransactionAsync` de `AppointmentService.ReserveAsync` para asegurar atomicidad completa.
3. **Pruebas automatizadas e Integración Continua:** Implementar pruebas de integración sobre `OscorpDbContext` y `AppointmentService` para validar el comportamiento del aislamiento `Serializable` y la restricción `UNIQUE` ante reservas simultáneas.

---

## MISIÓN 03 — Infrastructure Request (Proxmox)

Solicitud preliminar de infraestructura para migrar **OSCORP Medical** desde el entorno de desarrollo local (Visual Studio + Dev Tunnels) hacia un servidor dedicado en **Proxmox**:

1. **¿Qué componentes del producto necesitan instalarse en un servidor?**
* El ejecutable/publicación de la aplicación web **OSCORP.Web** (compilado en .NET 8).
* Un servidor web / proxy inverso (**Nginx** o **IIS**) para gestionar el tráfico HTTP/HTTPS externo hacia Kestrel (ASP.NET Core).
* El motor de base de datos **SQL Server** alojando la instancia `oscorp_db` (ejecutado mediante el script `database/script_oscorp_db.sql`).


2. **¿Qué sistema operativo y software se necesitan?**
* **Sistema Operativo:** Ubuntu Server 22.04 LTS (o Windows Server 2022).
* **Software requerido:**
* ASP.NET Core Runtime 8.0 (`aspnetcore-runtime-8.0`).
* Servidor Proxy Inverso: Nginx (en Linux) o IIS con .NET Hosting Bundle (en Windows).
* Motor SQL Server 2022 (`mssql-server` en Linux o instalación nativa en Windows).




3. **¿Cuántos recursos se requieren (vCPU, RAM y almacenamiento)?**
* **vCPU:** 2 núcleos virtuales.
* **Memoria RAM:** 4 GB (2 GB mínimos exigidos por el motor de SQL Server y 2 GB para el servidor web ASP.NET Core y procesos del sistema operativo).
* **Almacenamiento:** 30 GB en disco SSD (para el sistema operativo, runtimes, logs de aplicación y crecimiento de los registros clínicos en `oscorp_db`).


4. **¿Qué motor de base de datos y versión se utilizan?**
* **Motor:** Microsoft SQL Server 2022 (Developer o Express Edition).


5. **¿Cómo se conectarán los usuarios o las aplicaciones al servidor?**
* **Usuarios (Pacientes, Médicos y Administradores):** Mediante navegador web a través de HTTP/HTTPS (puertos `80` y `443`), reemplazando el enlace temporal de Dev Tunnels por una IP fija o dominio interno en Proxmox.
* **Aplicación a Base de Datos:** Conexión local interna vía TCP/IP (puerto `1433`) apuntando a `localhost` mediante la cadena de conexión `"OscorpConnection"` configurada en `appsettings.json` (cerrado al exterior por firewall).
* **Equipo de desarrollo:** Acceso administrativo mediante SSH (puerto `22`) para despliegue de actualizaciones.


6. **¿Qué justifica los recursos solicitados?**
* Actualmente el sistema opera de forma temporal mediante Visual Studio y Dev Tunnels en un equipo local. Para pasar a pruebas externas multiusuario, se requiere disponibilidad continua (24/7). La asignación de **2 vCPU y 4 GB de RAM** es el requerimiento técnico indispensable para que SQL Server 2022 y el runtime de .NET 8 operen simultáneamente sin cuellos de botella durante consultas concurrentes de horarios y transacciones `Serializable`.



