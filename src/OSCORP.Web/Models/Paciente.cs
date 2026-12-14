namespace OSCORP.Web.Models;

public class Paciente
{
    public int IdPaciente { get; set; }
    public string? Sexo { get; set; }
    public int? Edad { get; set; }
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public string? AntecedentesMedicos { get; set; }
    public Usuario? Usuario { get; set; }
}
