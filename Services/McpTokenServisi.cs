using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VeterinerKlinigiRandevuSistemi.Data;

namespace VeterinerKlinigiRandevuSistemi.Services;

public class McpTokenServisi : IMcpTokenServisi
{
    public const string LoginProviderAdi = "McpAccess";
    public const string TokenAdi = "BearerToken";
    private const string TokenOnEki = "vkmcp";
    private const int GizliVeriBaytSayisi = 32;
    private const int GecerlilikGunSayisi = 7;
    private const int KilitZamanAsimiMs = 10000;

    private readonly ApplicationDbContext _dbContext;

    public McpTokenServisi(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServisSonucu<McpTokenOlusturmaSonucu>> TokenOlusturAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<McpTokenOlusturmaSonucu>.Hata(
                ServisHataKodu.Yetkisiz,
                "Erişim anahtarı oluşturmak için oturum açmalısınız.");
        }

        var gizliBaytlar = RandomNumberGenerator.GetBytes(GizliVeriBaytSayisi);
        var gizliMetin = WebEncoders.Base64UrlEncode(gizliBaytlar);
        var hamToken = $"{TokenOnEki}.{kullaniciId}.{gizliMetin}";

        var ozetBaytlari = SHA256.HashData(Encoding.UTF8.GetBytes(gizliMetin));
        var ozetHex = Convert.ToHexString(ozetBaytlari);
        var sonGecerlilikUtc = DateTimeOffset.UtcNow.AddDays(GecerlilikGunSayisi);
        var saklanacakDeger = $"{ozetHex}|{sonGecerlilikUtc.ToString("O", CultureInfo.InvariantCulture)}";

        // Aynı SQL bağlantısı ve transaction içinde kullanıcı bazlı sp_getapplock ile atomik döndürme.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var kilitSonucu = await KullaniciKilidiAlAsync(transaction, kullaniciId, cancellationToken);
            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return RandevuServisi.KilitHatasiDondur<McpTokenOlusturmaSonucu>(kilitSonucu);
            }

            var kullaniciVarMi = await _dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id == kullaniciId, cancellationToken);

            if (!kullaniciVarMi)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<McpTokenOlusturmaSonucu>.Hata(
                    ServisHataKodu.Yetkisiz,
                    "Kullanıcı hesabı bulunamadı.");
            }

            var mevcutKayit = await _dbContext.UserTokens
                .FirstOrDefaultAsync(
                    t => t.UserId == kullaniciId
                         && t.LoginProvider == LoginProviderAdi
                         && t.Name == TokenAdi,
                    cancellationToken);

            if (mevcutKayit is null)
            {
                _dbContext.UserTokens.Add(new IdentityUserToken<string>
                {
                    UserId = kullaniciId,
                    LoginProvider = LoginProviderAdi,
                    Name = TokenAdi,
                    Value = saklanacakDeger
                });
            }
            else
            {
                mevcutKayit.Value = saklanacakDeger;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await GuvenliRollbackAsync(transaction);
            return ServisSonucu<McpTokenOlusturmaSonucu>.Hata(
                ServisHataKodu.VeritabaniHatasi,
                "Erişim anahtarı kaydedilirken bir hata oluştu. Lütfen tekrar deneyin.");
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return RandevuServisi.SqlHataKodunuSiniflandir<McpTokenOlusturmaSonucu>(ex.Number);
        }

        return ServisSonucu<McpTokenOlusturmaSonucu>.Basari(
            new McpTokenOlusturmaSonucu
            {
                Token = hamToken,
                SonGecerlilikTarihiUtc = sonGecerlilikUtc
            },
            "MCP erişim anahtarı oluşturuldu.");
    }

    public async Task<ServisSonucu> TokenIptalEtAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu.Hata(
                ServisHataKodu.Yetkisiz,
                "Erişim anahtarını iptal etmek için oturum açmalısınız.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var kilitSonucu = await KullaniciKilidiAlAsync(transaction, kullaniciId, cancellationToken);
            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return RandevuServisi.KilitHatasiDondur<object>(kilitSonucu);
            }

            var mevcutKayit = await _dbContext.UserTokens
                .FirstOrDefaultAsync(
                    t => t.UserId == kullaniciId
                         && t.LoginProvider == LoginProviderAdi
                         && t.Name == TokenAdi,
                    cancellationToken);

            if (mevcutKayit is not null)
            {
                _dbContext.UserTokens.Remove(mevcutKayit);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await GuvenliRollbackAsync(transaction);
            return ServisSonucu.Hata(
                ServisHataKodu.VeritabaniHatasi,
                "Erişim anahtarı iptal edilirken bir hata oluştu. Lütfen tekrar deneyin.");
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return RandevuServisi.SqlHataKodunuSiniflandir<object>(ex.Number);
        }

        return ServisSonucu.Basari("MCP erişim anahtarı iptal edildi.");
    }

    public async Task<string?> TokenDogrulaVeKullaniciIdGetirAsync(
        string hamToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(hamToken))
        {
            return null;
        }

        var parcalar = hamToken.Trim().Split('.');
        if (parcalar.Length != 3 || !string.Equals(parcalar[0], TokenOnEki, StringComparison.Ordinal))
        {
            return null;
        }

        var kullaniciId = parcalar[1];
        var gizliMetin = parcalar[2];

        if (string.IsNullOrWhiteSpace(kullaniciId)
            || kullaniciId.Length > 450
            || string.IsNullOrWhiteSpace(gizliMetin)
            || gizliMetin.Length > 256)
        {
            return null;
        }

        var kayit = await _dbContext.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.UserId == kullaniciId
                     && t.LoginProvider == LoginProviderAdi
                     && t.Name == TokenAdi,
                cancellationToken);

        if (kayit is null || string.IsNullOrWhiteSpace(kayit.Value))
        {
            return null;
        }

        var degerParcalari = kayit.Value.Split('|');
        if (degerParcalari.Length != 2)
        {
            return null;
        }

        if (!DateTimeOffset.TryParse(
                degerParcalari[1],
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var sonGecerlilikUtc)
            || DateTimeOffset.UtcNow >= sonGecerlilikUtc)
        {
            return null;
        }

        byte[] kayitliOzet;
        try
        {
            kayitliOzet = Convert.FromHexString(degerParcalari[0]);
        }
        catch (FormatException)
        {
            return null;
        }

        var adayOzet = SHA256.HashData(Encoding.UTF8.GetBytes(gizliMetin));
        if (kayitliOzet.Length != adayOzet.Length
            || !CryptographicOperations.FixedTimeEquals(kayitliOzet, adayOzet))
        {
            return null;
        }

        return kullaniciId;
    }

    private async Task<int> KullaniciKilidiAlAsync(
        IDbContextTransaction transaction,
        string kullaniciId,
        CancellationToken cancellationToken)
    {
        var kilitKaynagi = $"McpToken:User:{kullaniciId}";
        var connection = _dbContext.Database.GetDbConnection();

        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText =
            "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = @timeout;";

        var resourceParam = command.CreateParameter();
        resourceParam.ParameterName = "@resource";
        resourceParam.DbType = DbType.String;
        resourceParam.Size = 255;
        resourceParam.Value = kilitKaynagi;
        command.Parameters.Add(resourceParam);

        var timeoutParam = command.CreateParameter();
        timeoutParam.ParameterName = "@timeout";
        timeoutParam.DbType = DbType.Int32;
        timeoutParam.Value = KilitZamanAsimiMs;
        command.Parameters.Add(timeoutParam);

        var resultParam = command.CreateParameter();
        resultParam.ParameterName = "@result";
        resultParam.DbType = DbType.Int32;
        resultParam.Direction = ParameterDirection.Output;
        command.Parameters.Add(resultParam);

        await command.ExecuteNonQueryAsync(cancellationToken);

        return resultParam.Value is int kod ? kod : -999;
    }

    private static async Task GuvenliRollbackAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch (SqlException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }
}
