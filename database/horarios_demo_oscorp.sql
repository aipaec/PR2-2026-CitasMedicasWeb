USE oscorp_db;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Base DATE = DATEADD(DAY, 1, CONVERT(date, GETDATE()));

INSERT INTO dbo.horarios (id_doctor, fecha, hora_inicio, hora_fin, estado)
SELECT d.id_doctor, slot.fecha, horas.inicio, horas.fin, 'Disponible'
FROM dbo.doctores d
JOIN dbo.usuarios u ON u.id_usuario = d.id_doctor
CROSS JOIN (VALUES (0), (1), (2)) AS dias(numero)
CROSS JOIN (VALUES ('09:00', '09:30'), ('10:00', '10:30')) AS horas(inicio, fin)
CROSS APPLY (SELECT DATEADD(DAY, dias.numero, @Base) AS fecha) AS slot
WHERE d.aprobado = 1
  AND u.correo IN ('roberto.gomez@oscorp.com', 'maria.delgado@oscorp.com',
                   'carlos.mendoza@oscorp.com', 'ana.torres@oscorp.com', 'luis.paredes@oscorp.com')
  AND NOT EXISTS (
      SELECT 1 FROM dbo.horarios h WITH (UPDLOCK, HOLDLOCK)
      WHERE h.id_doctor = d.id_doctor AND h.fecha = slot.fecha
        AND h.estado <> 'Cancelado'
        AND h.hora_inicio < CONVERT(time, horas.fin)
        AND h.hora_fin > CONVERT(time, horas.inicio)
  );

SELECT @@ROWCOUNT AS horarios_agregados;
COMMIT TRANSACTION;
