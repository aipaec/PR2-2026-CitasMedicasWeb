# Validación del producto · Hito 5

Versión funcional de referencia: [ce410bc](https://github.com/aipaec/PR2-2026-CitasMedicasWeb/commit/ce410bc6c5fd5c3022b73504c2ce321e8e518d4f).

## Resultados observados

- La compilación local de la versión con notas clínicas terminó con 0 errores y 0 advertencias.
- En capturas del entorno local se observó la portada, el acceso de paciente a **Mis citas** y el panel de administración con una solicitud pendiente. Adjuntar capturas depuradas antes de cerrar el informe.
- Durante la instalación se detectaron una conexión apuntando a otra instancia y columnas clínicas ausentes. Se documentó la configuración local y se agregó la actualización aditiva. Queda por repetir la instalación desde cero y registrar el resultado.

## Pruebas de aceptación pendientes de evidenciar

| Caso | Resultado esperado | Estado |
|---|---|---|
| Solicitud y aprobación médica | El médico pendiente no accede a la agenda. Después de aprobarlo, puede ingresar. | Pendiente de evidencia |
| Publicación de horarios | Un médico aprobado publica un turno futuro. Un horario cruzado se rechaza. | Pendiente de evidencia |
| Reserva y comprobante | La cita aparece en Mis citas y se puede abrir el comprobante. | Evidencia aportada por el equipo |
| Agenda del médico | El médico asignado ve la cita reservada. | Pendiente de evidencia |
| Dos pacientes, un horario | Solo se guarda una cita para el mismo turno. | Pendiente de evidencia |
| Notas de una cita | El médico asignado guarda y vuelve a abrir las notas. Otro médico queda sin acceso a la cita. | Pendiente de evidencia |
| Instalación independiente | Otro integrante configura una base de prueba y reproduce el flujo siguiendo el manual. | Pendiente de evidencia |

La entrega se probó en un entorno de desarrollo. Quedan pendientes pruebas automatizadas y la validación de un despliegue estable.

## Evidencia de la portada

La portada local respondió con HTTP 200. En esta sesión, los formularios devolvieron HTTP 500 y la conexión directa a SQL Server falló por autenticación de Windows. Todavía se requiere una ejecución funcional con una base de pruebas para evidenciar el flujo de reservas.

[Captura de la portada](evidencias/01-portada.png)

## Evidencia aportada por el equipo

Las capturas del entorno local muestran la [gestión de médicos](evidencias/02-gestion-medicos.webp), los [horarios registrados](evidencias/03-horarios.webp), el [formulario](evidencias/05-formulario.webp), la [confirmación de la cita](evidencias/06-reserva-confirmada.webp) y su [comprobante](evidencias/07-comprobante.webp). Se ocultaron identificadores visibles y datos clínicos antes de publicar.

Los estados Disponible y Ocupado son visibles en el panel de horarios. La prueba concurrente con dos pacientes y la visualización en la agenda del médico siguen pendientes de evidencia.
