namespace VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

public class KlinikApiDto
{
    public int Id { get; init; }
    public string Ad { get; init; } = string.Empty;
    public string Adres { get; init; } = string.Empty;
    public string Telefon { get; init; } = string.Empty;
    public string? Eposta { get; init; }
    public string AcilisSaati { get; init; } = string.Empty;
    public string KapanisSaati { get; init; } = string.Empty;
    public string? CalismaGunleri { get; init; }
    public string? Aciklama { get; init; }
    public int AktifHizmetSayisi { get; init; }
    public int AktifVeterinerSayisi { get; init; }
}

public class HizmetApiDto
{
    public int Id { get; init; }
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
    public string Ad { get; init; } = string.Empty;
    public string? Aciklama { get; init; }
    public int SureDakika { get; init; }
    public decimal Ucret { get; init; }
}

public class CalismaSaatiApiDto
{
    public int Id { get; init; }
    public DayOfWeek Gun { get; init; }
    public string GunAdi { get; init; } = string.Empty;
    public string BaslangicSaati { get; init; } = string.Empty;
    public string BitisSaati { get; init; } = string.Empty;
}

public class VeterinerApiDto
{
    public int Id { get; init; }
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
    public string AdSoyad { get; init; } = string.Empty;
    public string? Unvan { get; init; }
    public string Telefon { get; init; } = string.Empty;
    public string Eposta { get; init; } = string.Empty;
    public IReadOnlyList<string> Uzmanliklar { get; init; } = [];
    public IReadOnlyList<HizmetApiDto> Hizmetler { get; init; } = [];
    public IReadOnlyList<CalismaSaatiApiDto> CalismaSaatleri { get; init; } = [];
}

public class UygunVeterinerApiDto
{
    public int VeterinerId { get; init; }
    public string VeterinerAdSoyad { get; init; } = string.Empty;
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
    public IReadOnlyList<string> Uzmanliklar { get; init; } = [];
    public int UygunSlotSayisi { get; init; }
    public string IlkUygunSaat { get; init; } = string.Empty;
    public string SonUygunSaat { get; init; } = string.Empty;
}
