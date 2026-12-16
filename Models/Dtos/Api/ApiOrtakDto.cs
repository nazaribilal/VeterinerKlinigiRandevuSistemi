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

public class McpTokenYanitiDto
{
    public string HeaderName { get; init; } = "Authorization";
    public string Prefix { get; init; } = "Bearer";
    public string Token { get; init; } = string.Empty;
    public DateTimeOffset SonGecerlilikTarihiUtc { get; init; }
    public string Uyari { get; init; } =
        "Bu erişim anahtarı güvenlik nedeniyle yalnızca bir kez gösterilir. Güvenli bir yerde saklayın; yeni anahtar üretildiğinde önceki anahtar otomatik olarak geçersiz olur.";
}
