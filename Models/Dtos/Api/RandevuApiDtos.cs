using System.ComponentModel.DataAnnotations;
using VeterinerKlinigiRandevuSistemi.Models.Enums;

namespace VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

public class RandevuApiDto
{
    public int Id { get; init; }
    public int EvcilHayvanId { get; init; }
    public string EvcilHayvanAd { get; init; } = string.Empty;
    public string EvcilHayvanTur { get; init; } = string.Empty;
    public string SahipAdSoyad { get; init; } = string.Empty;
    public string SahipTelefon { get; init; } = string.Empty;
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
    public int HizmetId { get; init; }
    public string HizmetAd { get; init; } = string.Empty;
    public int VeterinerId { get; init; }
    public string VeterinerAdSoyad { get; init; } = string.Empty;
    public DateTime BaslangicTarihSaat { get; init; }
    public DateTime BitisTarihSaat { get; init; }
    public int SureDakika { get; init; }
    public decimal Ucret { get; init; }
    public RandevuDurumu Durum { get; init; }
    public string DurumAdi { get; init; } = string.Empty;
    public string? Aciklama { get; init; }
    public string? DurumNotu { get; init; }
    public DateTime OlusturulmaTarihi { get; init; }
    public DateTime? GuncellenmeTarihi { get; init; }
    public int? MuayeneNotuId { get; init; }
}

public class RandevuOlusturApiIstegi
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
    public int EvcilHayvanId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik ID giriniz.")]
    public int? KlinikId { get; init; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
    public int HizmetId { get; init; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner ID giriniz.")]
    public int VeterinerId { get; init; }

    [Required(ErrorMessage = "Randevu başlangıç tarih ve saati zorunludur.")]
    public DateTime BaslangicTarihSaat { get; init; }

    [StringLength(500, ErrorMessage = "Randevu açıklaması en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; init; }
}

public class RandevuDurumIslemApiIstegi
{
    [StringLength(500, ErrorMessage = "Durum notu en fazla 500 karakter olabilir.")]
    public string? DurumNotu { get; init; }
}
