using System.ComponentModel.DataAnnotations;

namespace OSCORP.Web.ViewModels;

public class EditDoctorViewModel
{
    [Required, StringLength(100)]
    public string Nombre { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una especialidad.")]
    public int IdEspecialidad { get; set; }
}
