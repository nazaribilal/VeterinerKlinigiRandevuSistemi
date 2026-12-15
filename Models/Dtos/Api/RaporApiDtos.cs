namespace VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

public class RandevuDurumDagilimiDto
{
    public int ToplamRandevuSayisi { get; init; }
    public int BekleyenSayisi { get; init; }
    public int OnaylananSayisi { get; init; }
    public int ReddedilenSayisi { get; init; }
    public int IptalEdilenSayisi { get; init; }
    public int TamamlananSayisi { get; init; }
    public decimal GerceklesenCiro { get; init; }
    public decimal BeklenenCiro { get; init; }
}

public class HizmetCiroRaporSatiriDto : RandevuDurumDagilimiDto
{
    public int HizmetId { get; init; }
    public string HizmetAd { get; init; } = string.Empty;
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
}

public class HizmetCiroRaporuApiDto
{
    public DateOnly? BaslangicTarihi { get; init; }
    public DateOnly? BitisTarihi { get; init; }
    public int? KlinikId { get; init; }
    public RandevuDurumDagilimiDto GenelOzet { get; init; } = new();
    public IReadOnlyList<HizmetCiroRaporSatiriDto> Hizmetler { get; init; } = [];
}

public class VeterinerYogunlukRaporSatiriDto : RandevuDurumDagilimiDto
{
    public int VeterinerId { get; init; }
    public string VeterinerAdSoyad { get; init; } = string.Empty;
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
}

public class VeterinerYogunlukRaporuApiDto
{
    public DateOnly? BaslangicTarihi { get; init; }
    public DateOnly? BitisTarihi { get; init; }
    public int? KlinikId { get; init; }
    public RandevuDurumDagilimiDto GenelOzet { get; init; } = new();
    public IReadOnlyList<VeterinerYogunlukRaporSatiriDto> Veterinerler { get; init; } = [];
}
