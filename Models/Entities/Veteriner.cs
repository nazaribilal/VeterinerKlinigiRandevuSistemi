using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VeterinerKlinigiRandevuSistemi.Models.Identity;

namespace VeterinerKlinigiRandevuSistemi.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    // İleride ASP.NET Core Identity (AspNetUsers.Id) ile bire-bir ilişkilendirilecek alan
    [StringLength(450)]
    public string? KullaniciId { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "Ünvan en fazla 60 karakter olabilir.")]
    [Display(Name = "Ünvan")]
    public string? Unvan { get; set; }

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [StringLength(150, ErrorMessage = "E-posta adresi en fazla 150 karakter olabilir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Lisans numarası en fazla 50 karakter olabilir.")]
    [Display(Name = "Lisans / Diploma No")]
    public string? LisansNo { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string AdSoyad => string.IsNullOrWhiteSpace(Unvan) ? $"{Ad} {Soyad}" : $"{Unvan} {Ad} {Soyad}";

    public ApplicationUser? Kullanici { get; set; }
    public Klinik Klinik { get; set; } = null!;
    public ICollection<VeterinerUzmanlik> VeterinerUzmanliklar { get; set; } = new List<VeterinerUzmanlik>();
    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
