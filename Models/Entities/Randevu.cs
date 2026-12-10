using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VeterinerKlinigiRandevuSistemi.Models.Enums;

namespace VeterinerKlinigiRandevuSistemi.Models.Entities;

public class Randevu
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Randevu başlangıç tarih ve saati zorunludur.")]
    [Display(Name = "Başlangıç Tarih/Saat")]
    public DateTime BaslangicTarihSaat { get; set; }

    [Required(ErrorMessage = "Randevu bitiş tarih ve saati zorunludur.")]
    [Display(Name = "Bitiş Tarih/Saat")]
    public DateTime BitisTarihSaat { get; set; }

    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret bilgisi zorunludur.")]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Required]
    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Randevu Açıklaması")]
    public string? Aciklama { get; set; }

    [StringLength(500, ErrorMessage = "Durum notu en fazla 500 karakter olabilir.")]
    [Display(Name = "Durum / Ret Notu")]
    public string? DurumNotu { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.UtcNow;

    [Display(Name = "Güncellenme Tarihi")]
    public DateTime? GuncellenmeTarihi { get; set; }

    [NotMapped]
    public bool CakismaIcinAktifMi => Durum == RandevuDurumu.Bekliyor || Durum == RandevuDurumu.Onaylandi;

    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
    public MuayeneNotu? MuayeneNotu { get; set; }
}
