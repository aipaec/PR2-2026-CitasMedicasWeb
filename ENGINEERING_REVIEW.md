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

### Esquema y alcance

El script de `oscorp_db` define diez tablas. La matriz las enumera con sus nombres SQL. El rol se almacena en `usuarios.tipo_usuario`, que admite Paciente, Doctor y Administrador. [esquema SQL](database/script_oscorp_db.sql#L15-L110)

Esta revisión es **estática**. Los estados describen el código publicado y su relación con el alcance documentado del MVP de reservas. La arquitectura también enumera módulos clínicos previstos. Los `INSERT` del script son datos iniciales y quedan excluidos como evidencia de CRUD de la aplicación. Las pruebas de ejecución se realizarán en un paso posterior. [alcance de la aplicación](src/OSCORP.Web/README.md) [arquitectura prevista](docs/arquitectura.md#3-módulos-funcionales-previstos)

### Matriz CRUD de la aplicación

**Implementado** indica evidencia en código. **Pendiente** indica una operación requerida dentro del alcance sin implementación. **N/A** indica que la operación de tabla queda fuera del flujo del MVP, según la justificación de la fila. **Por verificar** indica evidencia insuficiente para cerrar la clasificación. La actualización de citas queda en este último estado porque se comprobó la ausencia de una acción en los controladores revisados y falta confirmar si el alcance aprobado exige esas transiciones. Las mejoras de integridad y seguridad pendientes se detallan después de la matriz.

| Tabla | Create | Read | Update | Delete | Evidencia y justificación |
| --- | --- | --- | --- | --- | --- |
| `usuarios` | Implementado | Implementado | Implementado | N/A | Registro de cuenta de paciente y consulta por correo para autenticación. El inicio de sesión actualiza el hash al validar una contraseña heredada. La administración física de cuentas queda fuera del flujo publicado. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L19-L35) [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L58-L81) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `especialidades` | N/A | Implementado | N/A | N/A | Se carga la especialidad asociada a cada doctor al consultar horarios y al mostrar el comprobante. El MVP usa el catálogo para consulta y no describe su administración desde la aplicación. [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L54-L69) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `medicamentos` | N/A | N/A | N/A | N/A | Existe en SQL y pertenece al módulo clínico previsto. El alcance de reservas del MVP y el contexto publicado no integran el catálogo. [esquema SQL](database/script_oscorp_db.sql#L15-L110) [contexto EF Core](src/OSCORP.Web/Data/OscorpDbContext.cs#L6-L14) [arquitectura prevista](docs/arquitectura.md#3-módulos-funcionales-previstos) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `pacientes` | Implementado | Implementado | N/A | N/A | El registro crea el perfil con el ID del usuario. El panel administrativo cuenta pacientes y la agenda médica carga el perfil asociado a la cita. El MVP no incluye editar ni borrar perfiles de paciente. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L68-L81) [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L14-L20) [DoctorController.cs](src/OSCORP.Web/Controllers/DoctorController.cs#L12-L21) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `doctores` | N/A | Implementado | N/A | N/A | El administrador consulta doctores al crear horarios y el paciente los consulta junto con los horarios. El alta de cuentas de doctor corresponde a un procedimiento administrativo fuera del registro público. El MVP no describe edición ni borrado de estos perfiles. [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L77-L82) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L65-L69) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `horarios` | Implementado | Implementado | Implementado | N/A | El administrador crea y lista horarios. El paciente consulta disponibilidad. Una reserva cambia el estado a Ocupado. La edición administrativa de fecha y horas y el borrado físico no forman parte del flujo publicado. [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L23-L75) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L65-L69) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `citas_medicas` | Implementado | Implementado | Por verificar | N/A | Reserva como Pendiente, consulta de citas propias, agenda del doctor y conteo administrativo. No se encontró acción que cancele o complete una cita ni que la elimine. El esquema admite Cancelada y Completada, pero debe confirmarse si esas transiciones forman parte del alcance aprobado. El flujo publicado conserva las citas y no contempla borrado físico. [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L15-L62) [DoctorController.cs](src/OSCORP.Web/Controllers/DoctorController.cs#L12-L21) [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L14-L20) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `comprobantes` | N/A | N/A | N/A | N/A | El contexto mapea la entidad. El comprobante del MVP se arma consultando la cita del paciente y se imprime desde el navegador. No se consulta ni persiste una fila de comprobantes para ese flujo. El alcance excluye cobros y registro de pagos. [Mapeo](src/OSCORP.Web/Data/OscorpDbContext.cs#L80-L89) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L54-L62) [Receipt.cshtml](src/OSCORP.Web/Views/Appointments/Receipt.cshtml#L1-L15) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `tratamientos` | N/A | N/A | N/A | N/A | El esquema vincula tratamientos con citas. La gestión clínica está prevista a futuro y no se integra en el contexto ni en el flujo de reserva del MVP. [esquema SQL](database/script_oscorp_db.sql#L15-L110) [contexto EF Core](src/OSCORP.Web/Data/OscorpDbContext.cs#L6-L14) [arquitectura prevista](docs/arquitectura.md#3-módulos-funcionales-previstos) [alcance de la aplicación](src/OSCORP.Web/README.md) |
| `tratamiento_medicamentos` | N/A | N/A | N/A | N/A | La tabla puente tiene clave primaria compuesta y guarda dosis y frecuencia. La relación existe en SQL y queda fuera del flujo publicado de reservas. [esquema SQL](database/script_oscorp_db.sql#L15-L110) [contexto EF Core](src/OSCORP.Web/Data/OscorpDbContext.cs#L6-L14) [arquitectura prevista](docs/arquitectura.md#3-módulos-funcionales-previstos) [alcance de la aplicación](src/OSCORP.Web/README.md) |

### Mejoras pendientes y prioridad

1. **Alta — Registro atómico y correo único.** Guardar el usuario y su perfil de paciente como una sola unidad. Actualmente hay dos llamadas a `SaveChangesAsync()` sin una transacción común en el registro. Si falla la segunda, puede quedar un usuario autenticable sin perfil. Normalizar el correo antes de comprobar duplicados y devolver un error controlado si la restricción única rechaza un registro concurrente. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L58-L81) [Restricción SQL](database/script_oscorp_db.sql#L15-L21)
2. **Alta — Integridad de horarios y reservas concurrentes.** La creación comprueba cruces antes de guardar. Proteger esa comprobación junto con la inserción y considerar una restricción SQL para exigir `hora_fin > hora_inicio`. La reserva ya utiliza `Serializable` y el esquema exige un único `id_horario` por cita. Verificar que dos solicitudes simultáneas produzcan una sola reserva y que un conflicto devuelva un resultado controlado. [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L37-L74) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [Restricciones SQL](database/script_oscorp_db.sql#L52-L75)
3. **Alta antes de desplegar — Credenciales y recuperación.** Retirar cuentas de muestra y completar la transición de contraseñas heredadas a hashes antes de deshabilitar la compatibilidad con texto plano. Configurar secretos fuera del repositorio y comprobar copias de seguridad mediante una restauración de prueba. [PasswordService.cs](src/OSCORP.Web/Services/PasswordService.cs#L5-L25) [alcance de la aplicación](src/OSCORP.Web/README.md)
4. **Alta — Pruebas de integración pendientes.** Usar una base SQL Server aislada para probar registro completo y fallo parcial, correos duplicados, actualización del hash, creación de horarios solapados, reserva simultánea y acceso al comprobante restringido al paciente propietario. Verificar mediante consultas a las tablas qué datos se guardan en cada escenario. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L19-L81) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L32-L62) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40)
5. **Condicionada al alcance — Cancelación, comprobantes persistentes y módulo clínico.** Si se aprueba cancelar y reutilizar un horario, definir primero cómo conservar el historial. Cambiar la cita a Cancelada y liberar el horario por sí solo dejaría vigente la restricción única y la comprobación de citas existentes. Si se requiere persistir comprobantes, definir cuándo se emiten y probar la relación única con la cita. La integración de tratamientos y medicamentos queda sujeta a la aprobación del módulo clínico. [Restricciones y tablas SQL](database/script_oscorp_db.sql#L64-L110) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [arquitectura prevista](docs/arquitectura.md#3-módulos-funcionales-previstos)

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



