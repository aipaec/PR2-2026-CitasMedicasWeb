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

El **alcance especificado** en el DOCX incluye el alta de médicos, la habilitación de horarios y las reservas por los roles indicados, el comprobante persistido y el registro de tratamientos con sus medicamentos. El **alcance implementado** publicado se concentra en el registro de pacientes, la creación de horarios por el administrador, la reserva por pacientes, la agenda y el comprobante imprimible. [Documento oficial de Requisitos y Casos de Uso](docs/requisitos/Documento%20de%20Requisitos%20y%20Casos%20de%20Uso.docx) · [README de la aplicación](src/OSCORP.Web/README.md)

La revisión es **estática**. Los estados describen operaciones respaldadas por código o brechas frente al DOCX. Los `INSERT` del script se excluyen como evidencia de CRUD de la aplicación. En el Paso 4 se aprobó la compilación y se comprobó la conectividad de SQL Server por separado. Las pruebas funcionales quedaron **no ejecutadas**.

### Matriz CRUD de la aplicación

**Implementado** indica evidencia en el código publicado. **Pendiente** indica una operación exigida por el DOCX, o necesaria para cumplirla, que carece de implementación. **N/A** indica que el DOCX no exige esa operación sobre la tabla. Cuando una operación depende del rol, la celda indica el estado por actor. [Documento oficial de Requisitos y Casos de Uso](docs/requisitos/Documento%20de%20Requisitos%20y%20Casos%20de%20Uso.docx)

| Tabla | Create | Read | Update | Delete | Requisitos y evidencia |
| --- | --- | --- | --- | --- | --- |
| `usuarios` | Implementado (paciente) / Pendiente (cuenta asociada al alta de doctor) | Implementado | Implementado | N/A | RF-01 y RF-02. El registro público inserta usuarios de tipo Paciente. El inicio de sesión consulta por correo y actualiza el hash al validar una contraseña heredada. El alta de doctor de RF-03 necesita una cuenta de usuario asociada por la clave compartida del esquema. No hay flujo publicado para ese alta. Ningún RF exige borrar cuentas. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L19-L35) [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L58-L81) [script_oscorp_db.sql](database/script_oscorp_db.sql#L37-L50) |
| `especialidades` | N/A | Implementado | N/A | N/A | RF-03 y CU-01 requieren asociar y consultar una especialidad existente. La disponibilidad y el comprobante cargan el catálogo asociado al doctor. El formulario muestra médico y especialidad dentro de cada opción de horario. CU-01 describe elegirlos como parte del flujo. El DOCX no exige altas, cambios ni bajas del catálogo desde la aplicación. [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L54-L69) [Book.cshtml](src/OSCORP.Web/Views/Appointments/Book.cshtml#L6-L20) |
| `medicamentos` | N/A | Pendiente | N/A | N/A | RF-07. Consultar medicamentos existentes es necesario para asociarlos a una receta, dada la clave foránea de la tabla puente. El contexto publicado carece de mapeo para el catálogo y no se encontró un flujo de selección. RF-07 no exige un CRUD administrativo del catálogo. [script_oscorp_db.sql](database/script_oscorp_db.sql#L31-L35) [script_oscorp_db.sql](database/script_oscorp_db.sql#L100-L110) [OscorpDbContext.cs](src/OSCORP.Web/Data/OscorpDbContext.cs#L6-L14) |
| `pacientes` | Implementado | Implementado | N/A | N/A | RF-02. El registro inserta el perfil con el ID del usuario. El administrador cuenta pacientes y la agenda médica carga el perfil. El SQL define la clave foránea con borrado en cascada, pero RF-02 no solicita una acción de borrado ni de edición de pacientes en la aplicación. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L68-L81) [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L14-L20) [DoctorController.cs](src/OSCORP.Web/Controllers/DoctorController.cs#L12-L21) [script_oscorp_db.sql](database/script_oscorp_db.sql#L37-L41) |
| `doctores` | Pendiente | Implementado | N/A | N/A | RF-03 exige registrar un doctor y asociarlo con una especialidad. El código consulta doctores al crear horarios y al mostrar disponibilidad. El mapeo de EF Core define la asociación, pero no existe una acción publicada de alta de doctor. RF-03 no exige edición ni eliminación. [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L77-L82) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L54-L69) [OscorpDbContext.cs](src/OSCORP.Web/Data/OscorpDbContext.cs#L44-L52) |
| `horarios` | Implementado (administrador) / Pendiente (doctor) | Implementado | Implementado | N/A | RF-04 y CU-01. El administrador crea y lista horarios. La agenda médica solo consulta citas del doctor. La reserva cambia el horario a Ocupado. El esquema admite Cancelado, pero la aplicación no expone esa transición. RF-04 describe los estados, sin un flujo explícito de cancelación, edición de intervalos o borrado físico. [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L11-L75) [DoctorController.cs](src/OSCORP.Web/Controllers/DoctorController.cs#L9-L23) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L65-L69) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [script_oscorp_db.sql](database/script_oscorp_db.sql#L52-L60) |
| `citas_medicas` | Implementado (paciente) / Pendiente (administrador) | Implementado | N/A | N/A | RF-05, RF-06 y CU-01. La acción Book está restringida a Paciente. El administrador puede contar citas y el doctor consulta su agenda. La transacción y la restricción UNIQUE respaldan la prevención de duplicados en código y esquema. El DOCX especifica el alta y la relación con un horario, sin exigir un flujo posterior para editar, completar, cancelar o borrar una cita. [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L12-L52) [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L14-L20) [DoctorController.cs](src/OSCORP.Web/Controllers/DoctorController.cs#L12-L21) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [script_oscorp_db.sql](database/script_oscorp_db.sql#L64-L76) |
| `comprobantes` | Pendiente | N/A | N/A | N/A | RF-07 exige emisión de factura o recibo y CU-01 exige guardar el comprobante automáticamente. EF Core mapea la tabla, pero la acción Receipt consulta la cita y la vista solo muestra el comprobante imprimible. No hay inserción ni lectura de la tabla en ese flujo. El DOCX no exige una consulta independiente de comprobantes persistidos, edición ni eliminación. [OscorpDbContext.cs](src/OSCORP.Web/Data/OscorpDbContext.cs#L80-L89) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L54-L62) [Receipt.cshtml](src/OSCORP.Web/Views/Appointments/Receipt.cshtml#L1-L15) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) |
| `tratamientos` | Pendiente | N/A | N/A | N/A | RF-07 exige registrar tratamientos asociados a la atención. La tabla está definida en SQL y falta su integración en EF Core y en la aplicación. El DOCX no especifica un flujo independiente de consulta, edición o borrado de tratamientos. [script_oscorp_db.sql](database/script_oscorp_db.sql#L89-L97) [OscorpDbContext.cs](src/OSCORP.Web/Data/OscorpDbContext.cs#L6-L14) |
| `tratamiento_medicamentos` | Pendiente | N/A | N/A | N/A | RF-07 exige guardar la relación de receta entre el tratamiento y los medicamentos. El SQL define la tabla puente con dosis y frecuencia. El contexto y los flujos publicados no la integran. El DOCX no exige un flujo independiente para consultar, modificar o borrar asociaciones ya registradas. [script_oscorp_db.sql](database/script_oscorp_db.sql#L100-L110) [OscorpDbContext.cs](src/OSCORP.Web/Data/OscorpDbContext.cs#L6-L14) |

**Trazabilidad adicional.** RF-01 exige distinguir los tres roles y menciona una tabla `roles`. La autenticación diferencia los roles mediante `usuarios.tipo_usuario`. El script no define una tabla `roles`. RF-04 y CU-01 contemplan la habilitación de turnos por el doctor, y RF-05 y CU-01 incluyen reservas por el administrador. Esos permisos faltan en el flujo publicado. [Documento oficial de Requisitos y Casos de Uso](docs/requisitos/Documento%20de%20Requisitos%20y%20Casos%20de%20Uso.docx) [script_oscorp_db.sql](database/script_oscorp_db.sql#L15-L22) [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L19-L52) [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L11-L38) [DoctorController.cs](src/OSCORP.Web/Controllers/DoctorController.cs#L9-L23) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L12-L42)

### Mejoras pendientes y prioridad

1. **Alta — Registro atómico y correo único.** Guardar el usuario y su perfil de paciente como una sola unidad. Actualmente hay dos llamadas a `SaveChangesAsync()` sin una transacción común en el registro. Si falla la segunda, puede quedar un usuario autenticable sin perfil. Normalizar el correo antes de comprobar duplicados y devolver un error controlado si la restricción única rechaza un registro concurrente. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L58-L81) [Restricción SQL](database/script_oscorp_db.sql#L15-L21)
2. **Alta — Integridad de horarios y reservas concurrentes.** La creación comprueba cruces antes de guardar. Proteger esa comprobación junto con la inserción y considerar una restricción SQL para exigir `hora_fin > hora_inicio`. La reserva ya utiliza `Serializable` y el esquema exige un único `id_horario` por cita. Verificar que dos solicitudes simultáneas produzcan una sola reserva y que un conflicto devuelva un resultado controlado. [AdminController.cs](src/OSCORP.Web/Controllers/AdminController.cs#L37-L74) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40) [Restricciones SQL](database/script_oscorp_db.sql#L52-L75)
3. **Alta antes de desplegar — Credenciales y recuperación.** Retirar cuentas de muestra y completar la transición de contraseñas heredadas a hashes antes de deshabilitar la compatibilidad con texto plano. Configurar secretos fuera del repositorio y comprobar copias de seguridad mediante una restauración de prueba. [PasswordService.cs](src/OSCORP.Web/Services/PasswordService.cs#L5-L25) [alcance de la aplicación](src/OSCORP.Web/README.md)
4. **Alta — Pruebas de integración pendientes.** Usar una base SQL Server aislada para probar registro completo y fallo parcial, correos duplicados, actualización del hash, creación de horarios solapados, reserva simultánea y acceso al comprobante restringido al paciente propietario. Verificar mediante consultas a las tablas qué datos se guardan en cada escenario. [AccountController.cs](src/OSCORP.Web/Controllers/AccountController.cs#L19-L81) [AppointmentsController.cs](src/OSCORP.Web/Controllers/AppointmentsController.cs#L32-L62) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40)
5. **Brechas del MVP — Altas, permisos y persistencia.** Priorizar el alta de doctores con su especialidad (RF-03), la creación de horarios por el doctor (RF-04 y CU-01) y la reserva por el administrador (RF-05 y CU-01). Implementar y verificar la creación automática del registro en `comprobantes` (RF-07 y CU-01), el alta de tratamientos y sus asociaciones con medicamentos (RF-07). Si se incorpora después un flujo de cancelación y reutilización de horarios, definir cómo conservar el historial y cómo se aplica la unicidad de las reservas. [Documento oficial de Requisitos y Casos de Uso](docs/requisitos/Documento%20de%20Requisitos%20y%20Casos%20de%20Uso.docx) [script_oscorp_db.sql](database/script_oscorp_db.sql#L64-L110) [AppointmentService.cs](src/OSCORP.Web/Services/AppointmentService.cs#L9-L40)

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
