using System.ComponentModel.DataAnnotations;

namespace OSCORP.Web.ViewModels;

public class ClinicalNotesViewModel
{
    [StringLength(1000)]
    public string? Antecedentes { get; set; }

    [StringLength(1000)]
    public string? Medicamentos { get; set; }
}
