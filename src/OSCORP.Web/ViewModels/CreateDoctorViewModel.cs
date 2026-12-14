using System.ComponentModel.DataAnnotations;

namespace OSCORP.Web.ViewModels;

public class CreateDoctorViewModel
{
    [Required, StringLength(100)]
    public string Nombre { get; set; } = "";

    [Required, StringLength(30, MinimumLength = 4)]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Usa solo letras, números, punto, guion o guion bajo.")]
    public string Usuario { get; set; } = "";

    [Required, MinLength(8), DataType(DataType.Password)]
    public string Contrasena { get; set; } = "";

    [Required, Range(1, int.MaxValue, ErrorMessage = "Selecciona una especialidad.")]
    public int IdEspecialidad { get; set; }
}
