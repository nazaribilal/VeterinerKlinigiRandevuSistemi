using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.Entities;

public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    public ICollection<VeterinerUzmanlik> VeterinerUzmanliklar { get; set; } = new List<VeterinerUzmanlik>();
}
