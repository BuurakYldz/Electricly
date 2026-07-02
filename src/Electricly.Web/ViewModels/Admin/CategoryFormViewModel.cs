using System.ComponentModel.DataAnnotations;

namespace Electricly.Web.ViewModels.Admin;

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [Display(Name = "Kategori Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug zorunludur.")]
    public string Slug { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
}
