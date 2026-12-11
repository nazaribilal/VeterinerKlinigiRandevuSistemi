using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinigiRandevuSistemi.Models.Entities;

namespace VeterinerKlinigiRandevuSistemi.Models.Identity;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string AdSoyad => $"{Ad} {Soyad}".Trim();

    public EvcilHayvanSahibi? EvcilHayvanSahibi { get; set; }
    public Veteriner? Veteriner { get; set; }
}
