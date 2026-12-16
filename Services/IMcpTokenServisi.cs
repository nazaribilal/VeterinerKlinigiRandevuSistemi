namespace VeterinerKlinigiRandevuSistemi.Services;

public class McpTokenOlusturmaSonucu
{
    public string Token { get; init; } = string.Empty;
    public DateTimeOffset SonGecerlilikTarihiUtc { get; init; }
}

public interface IMcpTokenServisi
{
    Task<ServisSonucu<McpTokenOlusturmaSonucu>> TokenOlusturAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu> TokenIptalEtAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default);

    Task<string?> TokenDogrulaVeKullaniciIdGetirAsync(
        string hamToken,
        CancellationToken cancellationToken = default);
}
