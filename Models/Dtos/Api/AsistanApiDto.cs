using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

public class AsistanMesajIstegiDto
{
    [Required(ErrorMessage = "Lütfen bir mesaj yazınız.")]
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Mesaj en fazla 500 karakter olabilir.")]
    public string Mesaj { get; set; } = string.Empty;
}

public class AsistanRandevuOnayIstegiDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Randevu başlangıç tarih ve saati zorunludur.")]
    [StringLength(32)]
    public string BaslangicTarihSaat { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; set; }

    public bool Onaylandi { get; set; }
}

public class AsistanRandevuOnayOnerisiDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAd { get; set; } = string.Empty;
    public int KlinikId { get; set; }
    public string KlinikAd { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAd { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string BaslangicTarihSaat { get; set; } = string.Empty;
    public string GorunenTarihSaat { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
}

public class AsistanMesajYanitiDto
{
    public bool BasariliMi { get; set; } = true;
    public string Yanit { get; set; } = string.Empty;
    public string? KullanilanMcpAraci { get; set; }
    public string DemoBilgiNotu { get; set; } =
        "Kural tabanlı MCP Demo Asistanı — harici ücretli LLM kullanmaz; gerçek MCP araçlarını ve veritabanını çağırır.";
    public IReadOnlyList<string> OnerilenKomutlar { get; set; } = [];
    public AsistanRandevuOnayOnerisiDto? BekleyenRandevuOnayi { get; set; }
}
