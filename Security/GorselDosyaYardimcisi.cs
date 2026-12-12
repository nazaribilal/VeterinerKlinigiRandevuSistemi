namespace VeterinerKlinigiRandevuSistemi.Security;

public readonly record struct GorselDogrulamaSonucu(
    bool GecerliMi,
    string? HataMesaji,
    string? NormalizeUzanti,
    string? IcerikTuru);

public static class GorselDosyaYardimcisi
{
    public const long MaksimumBoyutBayt = 2 * 1024 * 1024; // 2 MB
    public const long MaksimumIstekBoyutuBayt = 3 * 1024 * 1024; // 3 MB multipart toplam sınırı

    private static readonly Dictionary<string, string> UzantiMimeHaritasi = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    private static readonly byte[] PngImzasi = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static async Task<GorselDogrulamaSonucu> DogrulaAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
        {
            return new GorselDogrulamaSonucu(false, "Boş dosya yüklenemez.", null, null);
        }

        if (file.Length > MaksimumBoyutBayt)
        {
            return new GorselDogrulamaSonucu(false, "Fotoğraf boyutu en fazla 2 MB olabilir.", null, null);
        }

        var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !UzantiMimeHaritasi.TryGetValue(extension, out var beklenenMime))
        {
            return new GorselDogrulamaSonucu(false, "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.", null, null);
        }

        // İstemci Content-Type başlığı izin verilen kesin MIME türüyle ve uzantıyla birebir eşleşmelidir.
        var gonderilenMime = (file.ContentType ?? string.Empty).Split(';')[0].Trim();
        if (!string.Equals(gonderilenMime, beklenenMime, StringComparison.OrdinalIgnoreCase))
        {
            return new GorselDogrulamaSonucu(false, "Dosya MIME türü, dosya uzantısıyla uyumlu değil.", null, null);
        }

        // Gerçek dosya içeriğinin başlık baytlarını (magic bytes) oku ve doğrula.
        var baslik = new byte[12];
        int okunan;
        await using (var stream = file.OpenReadStream())
        {
            okunan = await ReadHeaderBytesAsync(stream, baslik, cancellationToken);
        }

        var tespitEdilenMime = TespitEtMagicBytes(baslik, okunan);
        if (tespitEdilenMime is null)
        {
            return new GorselDogrulamaSonucu(false, "Dosya içeriği geçerli bir JPEG, PNG veya WEBP görseli değil.", null, null);
        }

        if (!string.Equals(tespitEdilenMime, beklenenMime, StringComparison.OrdinalIgnoreCase))
        {
            return new GorselDogrulamaSonucu(false, "Dosya içeriği, uzantı ve MIME türü ile uyuşmuyor.", null, null);
        }

        var normalizeUzanti = extension == ".jpeg" ? ".jpg" : extension;
        return new GorselDogrulamaSonucu(true, null, normalizeUzanti, beklenenMime);
    }

    public static string? UzantiyaGoreMimeGetir(string dosyaAdi)
    {
        var ext = Path.GetExtension(dosyaAdi);
        return !string.IsNullOrWhiteSpace(ext) && UzantiMimeHaritasi.TryGetValue(ext, out var mime)
            ? mime
            : null;
    }

    private static async Task<int> ReadHeaderBytesAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var toplam = 0;
        while (toplam < buffer.Length)
        {
            var adet = await stream.ReadAsync(buffer.AsMemory(toplam, buffer.Length - toplam), cancellationToken);
            if (adet == 0)
            {
                break;
            }

            toplam += adet;
        }

        return toplam;
    }

    private static string? TespitEtMagicBytes(byte[] baslik, int okunan)
    {
        // JPEG: FF D8 FF
        if (okunan >= 3 && baslik[0] == 0xFF && baslik[1] == 0xD8 && baslik[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (okunan >= 8 && baslik.AsSpan(0, 8).SequenceEqual(PngImzasi))
        {
            return "image/png";
        }

        // WEBP: RIFF....WEBP
        if (okunan >= 12 &&
            baslik[0] == (byte)'R' && baslik[1] == (byte)'I' && baslik[2] == (byte)'F' && baslik[3] == (byte)'F' &&
            baslik[8] == (byte)'W' && baslik[9] == (byte)'E' && baslik[10] == (byte)'B' && baslik[11] == (byte)'P')
        {
            return "image/webp";
        }

        return null;
    }
}
