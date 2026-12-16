# Manual técnico y de despliegue

## Requisitos y arranque local

1. Instala el SDK y el runtime de ASP.NET Core 8, SQL Server y un cliente como SSMS. Puedes usar Visual Studio con la carga de trabajo ASP.NET o la CLI de .NET.
2. Para una instancia de pruebas sin `oscorp_db`, ejecuta [el script base](../../database/script_oscorp_db.sql). Si la base ya existe, conserva sus datos y aplica directamente [el script aditivo](../../database/actualizar_datos_paciente_y_especialidades.sql). El script base recrea la base si ya existe.
3. Después de crear una base nueva, ejecuta también el script aditivo. Este incorpora los campos clínicos y los estados de aprobación.
4. Crea un archivo local `src/OSCORP.Web/appsettings.Development.json` con tu conexión. Ejemplo para una instancia local de pruebas que usa autenticación de Windows:

```json
{
  "ConnectionStrings": {
    "OscorpConnection": "Server=.\\SQLEXPRESS;Database=oscorp_db;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

5. Desde la raíz del repositorio ejecuta:

```bash
dotnet restore src/OSCORP.Web/OSCORP.Web.csproj
dotnet run --project src/OSCORP.Web/OSCORP.Web.csproj --launch-profile OSCORP.Web
```

Abre la URL que imprima la consola. En Visual Studio, abre el mismo proyecto y usa F5.

## Primera cuenta de administración

En una instalación nueva, registra una cuenta de paciente dedicada a administración desde la web. El responsable de la base verifica su nombre de usuario y le asigna el rol desde SSMS. Sustituye `usuario-administracion` por el usuario exacto de esa cuenta y vuelve a iniciar sesión.

```sql
USE oscorp_db;
UPDATE dbo.usuarios
SET tipo_usuario = 'Administrador'
WHERE correo = 'usuario-administracion' AND tipo_usuario = 'Paciente';
SELECT @@ROWCOUNT AS cuentas_modificadas;
```

Comprueba que el resultado sea una cuenta modificada. Desde el panel puedes habilitar médicos. Crea los turnos futuros desde la interfaz.

## Arquitectura y mantenimiento

| Componente | Responsabilidad |
|---|---|
| Vistas Razor y ViewModels | Presentación y validación de los formularios de registro, agenda y reserva. |
| Controladores MVC | Rutas, autorización por rol, acceso a recursos propios y coordinación de las acciones. |
| `AppointmentService.ReserveAsync` | Comprueba el turno y guarda la cita, el comprobante y el cambio de estado dentro de una transacción. SQL Server aplica unicidad sobre el horario de la cita. |
| `OscorpDbContext` | Mapea las entidades y relaciones a SQL Server con Entity Framework Core. |
| `PasswordService` | Genera y verifica hashes de contraseñas. |

Consulta [Arquitectura](../arquitectura.md), [Modelo de datos](../modelo-de-datos.md) y [Validación](../validacion-h5.md). Para desplegar, usa el entorno Production, HTTPS con un certificado válido, configuración externa de la conexión, una cuenta SQL con permisos limitados y respaldos. Verifica la restauración del respaldo antes de aplicar cambios de esquema a una base con datos.
