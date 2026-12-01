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

Propuesta para un piloto académico con datos ficticios y acceso controlado. El aprovisionamiento requiere aprobación del docente.

### 1. ¿Qué componentes del producto necesitan instalarse en un servidor?

Una máquina virtual x86-64 en Proxmox VE alojará Nginx, la publicación de `OSCORP.Web` ejecutada por Kestrel como servicio de `systemd`, y SQL Server con almacenamiento persistente. Nginx recibirá las solicitudes HTTPS y las reenviará a Kestrel por loopback. Entity Framework Core conectará la aplicación con SQL Server en esa misma VM. La base del piloto tendrá un nombre propio y se inicializará mediante una copia revisada del DDL que omita el bloque de eliminación y recreación de `oscorp_db`. Las copias de seguridad se guardarán fuera de la VM. [Arquitectura](docs/arquitectura.md) · [Programa](src/OSCORP.Web/Program.cs) · [Esquema SQL](database/script_oscorp_db.sql)

### 2. ¿Qué sistema operativo y software se necesitan?

Se propone **Ubuntu Server 24.04 LTS x86-64**, con volumen ext4, Nginx, Kestrel bajo `systemd` y **SQL Server 2025 Express**, en una actualización acumulativa compatible con Ubuntu 24.04. Microsoft documenta esa combinación para SQL Server en Linux. La aplicación utiliza ASP.NET Core MVC y el proveedor SQL Server de EF Core 8.0.11 sobre `net8.0`. [Instalación oficial para Ubuntu](https://learn.microsoft.com/en-us/sql/linux/install-upgrade/quickstart-install-ubuntu?view=sql-server-ver17) · [Hospedaje con Nginx](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/linux-nginx?view=aspnetcore-8.0) · [Proyecto](src/OSCORP.Web/OSCORP.Web.csproj)

Para reproducir la compilación actual se requiere el runtime ASP.NET Core 8 x64 en una publicación dependiente del framework. Microsoft indica que .NET 8 está fuera de soporte. Su uso quedaría limitado a una prueba académica aislada, con autorización explícita del docente. Antes de habilitar acceso externo sostenido o usar datos reales, actualizar a una versión de .NET con soporte y repetir compilación, pruebas funcionales y pruebas de conexión. [Ciclo de vida de .NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

### 3. ¿Cuántos recursos se requieren?

| Recurso | Mínimo publicado para SQL Server en Linux | Propuesta inicial para la VM compartida |
| --- | --- | --- |
| CPU | 2 núcleos x64, 2 GHz | 4 vCPU |
| RAM | 2 GB para iniciar el motor | 8 GB para Ubuntu, SQL Server, ASP.NET Core y Nginx |
| Disco | 6 GB y sistema de archivos ext4 o XFS | 60 GB SSD para sistema, aplicación, base, logs y margen de crecimiento |

Los mínimos publicados corresponden al motor. La propuesta cubre una VM de piloto y queda sujeta a medición. Definir límites de memoria para SQL Server dejando capacidad al sistema y a Kestrel. Dimensionar por separado el destino y la retención de las copias de seguridad. [Requisitos de SQL Server en Linux](https://learn.microsoft.com/en-us/sql/linux/install-upgrade/setup)

### 4. ¿Qué motor de base de datos y versión se utilizan?

**Desarrollo verificado:** el Paso 4 confirmó conectividad a la instancia local de Windows `SQLEXPRESS`, que respondió como SQL Server Express de 64 bits. Esa consulta no registró la versión ni la compilación del motor. La versión de LocalDB detectada corresponde a una instalación distinta. Obtener `SERVERPROPERTY('ProductVersion')` y `SERVERPROPERTY('ProductLevel')` si se necesita documentar la versión de esa instancia.

**Despliegue propuesto:** SQL Server 2025 Express para Linux. Registrar la actualización acumulativa instalada y validar el esquema, los límites de la edición y las operaciones de EF Core en la VM. [Ediciones de SQL Server 2025 en Linux](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-editions-and-components-2025?view=sql-server-ver17) · [Configuración de desarrollo](src/OSCORP.Web/appsettings.json)

### 5. ¿Cómo se conectarán los usuarios, la aplicación y el equipo administrador?

- **Acceso web.** Los usuarios acceden por HTTPS (TCP 443) con DNS y certificado válido para el nombre aprobado. Si se habilita TCP 80, se usa solo para redirigir a HTTPS. Nginx termina TLS y reenvía a Kestrel por loopback. El código actual activa la redirección HTTPS y HSTS fuera de desarrollo. Antes del piloto, configurar el procesamiento de encabezados reenviados únicamente desde el proxy de confianza y comprobar el esquema original, las redirecciones y las cookies seguras. [Programa](src/OSCORP.Web/Program.cs) · [Guía de proxy de ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/linux-nginx?view=aspnetcore-8.0)
- **Acceso a SQL Server.** La configuración de desarrollo usa `Trusted_Connection=True` para la autenticación integrada de Windows. En la VM Linux propuesta, sin integración con Active Directory, reemplazarla por un usuario SQL exclusivo de la aplicación y permisos mínimos sobre la base del piloto. Inyectar el secreto con la configuración protegida del servicio mediante `ConnectionStrings__OscorpConnection`. Usar cifrado con validación del certificado del servidor y un nombre que coincida con él. Restringir TCP 1433 al acceso local de la aplicación y bloquearlo desde redes externas. [Configuración actual](src/OSCORP.Web/appsettings.json) · [Cadenas de conexión de SqlClient](https://learn.microsoft.com/en-us/sql/connect/ado-net/connection-string-syntax)
- **Administración.** Restringir SSH con claves y la consola de Proxmox a la red de administración o VPN. Ejecutar la aplicación con una cuenta de servicio sin privilegios administrativos. Mantener parches, registros sin secretos, alertas de uso de disco y copias con restauración probada. Usar datos ficticios y cuentas de QA gestionadas fuera del script de demostración. [Configuración de seguridad del proyecto](docs/arquitectura.md#5-seguridad-y-configuración)

### 6. ¿Qué justifica los recursos solicitados y qué debe aprobar el docente?

El Paso 4 aprobó la restauración y la compilación con el SDK 11 para el destino `net8.0`, con cero errores y cero advertencias. Una consulta independiente con `sqlcmd` confirmó acceso a SQL Server Express. El arranque y las pruebas funcionales quedaron bloqueados por la ausencia de una base OSCORP confirmada como aislada y del runtime compartido ASP.NET Core 8. La conexión desde la aplicación, la persistencia y el comportamiento ante reservas simultáneas siguen sin comprobarse.

La asignación inicial de 4 vCPU, 8 GB de RAM y 60 GB SSD permite evaluar la convivencia del motor y la aplicación. Siguen pendientes la concurrencia esperada, el consumo de CPU y RAM, la latencia de las reservas, la actividad de disco y el crecimiento de datos y logs. Medir estos indicadores en un piloto con datos ficticios, incluyendo reservas concurrentes del mismo horario. Ajustar recursos y acordar el horario de servicio a partir de los resultados. [Servicio de reservas](src/OSCORP.Web/Services/AppointmentService.cs)

**Decisiones del docente antes de aprovisionar:** aprobar el alcance y la duración del piloto, los recursos y el almacenamiento de respaldo, la plataforma y edición de base de datos, el uso académico temporal de .NET 8 o su actualización previa, la red y el acceso HTTPS, y quién administrará la VM, las credenciales y las restauraciones. Acordar los criterios para habilitar acceso externo tras verificar autenticación, registro, horarios, agenda, comprobantes, persistencia y reserva duplicada.
