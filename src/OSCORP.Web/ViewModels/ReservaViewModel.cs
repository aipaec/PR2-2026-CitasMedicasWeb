using System.ComponentModel.DataAnnotations;

namespace OSCORP.Web.ViewModels;

public class ReservaViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un horario disponible.")]
    public int IdHorario { get; set; }

    [Required, Range(1, 120, ErrorMessage = "Ingresa una edad válida.")]
    public int Edad { get; set; }

    [Required, StringLength(20)]
    public string Sexo { get; set; } = "";

    [Required, Phone, StringLength(30)]
    public string Telefono { get; set; } = "";

    [StringLength(180)]
    public string? Direccion { get; set; }

    [Required, StringLength(255)]
    public string MotivoConsulta { get; set; } = "";

    [StringLength(1000)]
    public string? Sintomas { get; set; }

    [StringLength(500)]
    public string? Alergias { get; set; }

    [StringLength(500)]
    public string? MedicamentosActuales { get; set; }

    [StringLength(1000)]
    public string? AntecedentesMedicos { get; set; }
}
