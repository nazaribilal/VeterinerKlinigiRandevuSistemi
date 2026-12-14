using VeterinerKlinigiRandevuSistemi.Models.Enums;

namespace VeterinerKlinigiRandevuSistemi.Services;

public interface IRandevuServisi
{
    Task<ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>> UygunSaatleriGetirAsync(
        int hizmetId,
        DateOnly tarih,
        int? veterinerId = null,
        CancellationToken cancellationToken = default);

    Task<bool> CakismaVarMiAsync(
        int veterinerId,
        DateTime baslangicTarihSaat,
        DateTime bitisTarihSaat,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu<RandevuOzetDto>> RandevuOlusturAsync(
        string kullaniciId,
        RandevuOlusturIstegi istek,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu<RandevuOzetDto>> RandevuOnaylaAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu<RandevuOzetDto>> RandevuReddetAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu<RandevuOzetDto>> RandevuIptalEtAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu<RandevuOzetDto>> RandevuTamamlaAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RandevuOzetDto>> RandevulariListeleAsync(
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        RandevuDurumu? durumFiltresi = null,
        int? veterinerIdFiltresi = null,
        CancellationToken cancellationToken = default);

    Task<RandevuOzetDto?> RandevuDetayGetirAsync(
        int randevuId,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        CancellationToken cancellationToken = default);
}
