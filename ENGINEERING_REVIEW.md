```markdown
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

Revisión de la implementación técnica sobre el código fuente ubicado en `src/OSCORP.Web/` (ASP.NET Core MVC con .NET 8 y Entity Framework Core):

### 1. Lógica de programación (Variables, condicionales o ciclos)
* **Ubicación:** `src/OSCORP.Web/Services/AppointmentService.cs` (Líneas 18-24)
* **Código seleccionado:**
```csharp
if (schedule is null || schedule.Estado != "Disponible" || schedule.Fecha.Date < DateTime.Today)
    return (false, "Ese horario ya no está disponible. Selecciona otro.", null);

var alreadyReserved = await db.CitasMedicas.AnyAsync(c => c.IdHorario == scheduleId);
if (alreadyReserved)
    return (false, "Ese horario ya está ocupado. Selecciona otro.", null);

```

* **Explicación e importancia:** Evalúa mediante variables booleanas y condicionales (`if`) que el bloque de horario exista, tenga estado `"Disponible"`, no corresponda a una fecha pasada y no esté registrado previamente en `CitasMedicas`, evitando reservas duplicadas antes de confirmar la transacción.

### 2. Arreglos o colecciones

* **Ubicación:** `src/OSCORP.Web/Data/OscorpDbContext.cs` y Controladores (`db.Horarios`, `db.CitasMedicas`)
* **Código seleccionado:**

```csharp
// Consulta y filtrado sobre las colecciones DbSet<T> mapeadas en Entity Framework Core:
var schedule = await db.Horarios
    .FirstOrDefaultAsync(h => h.IdHorario == scheduleId);

var alreadyReserved = await db.CitasMedicas.AnyAsync(c => c.IdHorario == scheduleId);

```

* **Explicación e importancia:** El sistema utiliza colecciones tipadas (`DbSet<Horario>`, `DbSet<CitaMedica>`, `List<T>` en los ViewModels) para consultar, filtrar y proyectar conjuntos de médicos, especialidades y horarios disponibles desde SQL Server hacia las vistas del usuario.
* **Mejora pendiente:** Incorporar paginación (`Skip`/`Take`) en los listados extensos de citas e historiales cuando crezca el volumen de registros.

### 3. Programación Orientada a Objetos (POO)

* **Ubicación:** `src/OSCORP.Web/Models/Doctor.cs` y `src/OSCORP.Web/Models/Paciente.cs`
* **Código seleccionado:**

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

* **Explicación e importancia:** Aplica encapsulamiento mediante propiedades autoimplementadas (`get; set;`) y composición de objetos (`Usuario?`, `Especialidad?`), vinculando los perfiles especializados de `Doctor` y `Paciente` con la entidad base `Usuario` sin duplicar datos personales ni credenciales.

### 4. Formularios y eventos (Adaptación de Windows Forms a Entorno Web)

* **Estado:** **Implementado mediante Vistas Razor (HTML5 + Bootstrap + Tag Helpers) y Controladores MVC** *(Nota: Al ser una aplicación web en ASP.NET Core MVC y no de escritorio en Windows Forms, los formularios y eventos se gestionan mediante Tag Helpers `asp-controller`/`asp-action` y peticiones HTTP `POST`/`GET`).*
* **Ubicación:** `src/OSCORP.Web/Views/_ViewImports.cshtml` y Vistas de `Views/Account/` y `Views/Appointments/`
* **Código seleccionado:**

```html
@using OSCORP.Web
@using OSCORP.Web.Models
@using OSCORP.Web.ViewModels
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers

```

* **Explicación e importancia:** Habilita los *Tag Helpers* de ASP.NET Core MVC en todas las vistas Razor para enlazar fuertemente los formularios HTML con los `ViewModels` y disparar los eventos de envío hacia los controladores (`AccountController`, `AppointmentsController`).
* **Mejora pendiente:** Reforzar la validación del lado del cliente con mensajes de retroalimentación inmediata antes del envío al servidor.

### 5. Integración de C# con SQL Server

* **Ubicación:** `src/OSCORP.Web/Program.cs` (Líneas 10-12) y `src/OSCORP.Web/Services/AppointmentService.cs` (Líneas 12-38)
* **Código seleccionado:**

```csharp
// Registro del contexto SQL Server en Program.cs:
builder.Services.AddDbContext<OscorpDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("OscorpConnection")));

// Ejecución transaccional en AppointmentService.cs:
await using var transaction = await db.Database.BeginTransactionAsync(
    System.Data.IsolationLevel.Serializable);
// ...
db.CitasMedicas.Add(appointment);
await db.SaveChangesAsync();
await transaction.CommitAsync();

```

* **Explicación e importancia:** Conecta ASP.NET Core con SQL Server (`OscorpConnection`) mediante Entity Framework Core y ejecuta las reservas dentro de una transacción con nivel de aislamiento `Serializable`, garantizando integridad total al actualizar el estado del horario y guardar la cita médica.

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



```
