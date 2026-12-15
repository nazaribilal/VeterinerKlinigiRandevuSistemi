namespace VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

public class ApiHataYanitiDto
{
    public int DurumKodu { get; init; }
    public string HataKodu { get; init; } = string.Empty;
    public string Mesaj { get; init; } = string.Empty;
}

public class AntiforgeryTokenYanitiDto
{
    public string HeaderName { get; init; } = "X-CSRF-TOKEN";
    public string RequestToken { get; init; } = string.Empty;
}
