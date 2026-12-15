namespace VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

public class EvcilHayvanApiDto
{
    public int Id { get; init; }
    public string Ad { get; init; } = string.Empty;
    public string Tur { get; init; } = string.Empty;
    public string Irk { get; init; } = string.Empty;
    public DateOnly DogumTarihi { get; init; }
    public decimal KiloKg { get; init; }
    public string? Notlar { get; init; }
    public bool AktifMi { get; init; }
    public string SahipAdSoyad { get; init; } = string.Empty;
    public int AsiKaydiSayisi { get; init; }
    public int RandevuSayisi { get; init; }
}

public class AsiKaydiApiDto
{
    public int Id { get; init; }
    public int EvcilHayvanId { get; init; }
    public string AsiAdi { get; init; } = string.Empty;
    public DateOnly YapildigiTarih { get; init; }
    public DateOnly? SonrakiDozTarihi { get; init; }
    public int? SonrakiDozaKalanGun { get; init; }
    public string? Notlar { get; init; }
}

public class AsiTakvimiApiDto
{
    public int EvcilHayvanId { get; init; }
    public string EvcilHayvanAd { get; init; } = string.Empty;
    public string EvcilHayvanTur { get; init; } = string.Empty;
    public string SahipAdSoyad { get; init; } = string.Empty;
    public int YaklasanGunPenceresi { get; init; }
    public IReadOnlyList<AsiKaydiApiDto> GecmisAsilar { get; init; } = [];
    public IReadOnlyList<AsiKaydiApiDto> YaklasanAsilar { get; init; } = [];
    public IReadOnlyList<AsiKaydiApiDto> GecikmisAsilar { get; init; } = [];
}
