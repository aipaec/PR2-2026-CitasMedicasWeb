using System.ComponentModel.DataAnnotations;

namespace OSCORP.Web.ViewModels;

public class LoginViewModel
{
    [Required, StringLength(30, MinimumLength = 4)]
    public string Usuario { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Contrasena { get; set; } = "";
}
