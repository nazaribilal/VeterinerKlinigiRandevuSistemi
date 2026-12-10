using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.Entities;

public class MuayeneNotu
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Randevu seçimi zorunludur.")]
    [Display(Name = "Randevu")]
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Tanı bilgisi zorunludur.")]
    [StringLength(300, ErrorMessage = "Tanı en fazla 300 karakter olabilir.")]
    [Display(Name = "Tanı")]
    public string Tani { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tedavi bilgisi zorunludur.")]
    [StringLength(1000, ErrorMessage = "Tedavi bilgisi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Tedavi")]
    public string Tedavi { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Reçete en fazla 1000 karakter olabilir.")]
    [Display(Name = "Reçete")]
    public string? Recete { get; set; }

    [StringLength(1000, ErrorMessage = "Hekim notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hekim Notu")]
    public string? HekimNotu { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.UtcNow;

    [Display(Name = "Güncellenme Tarihi")]
    public DateTime? GuncellenmeTarihi { get; set; }

    public Randevu Randevu { get; set; } = null!;
}
