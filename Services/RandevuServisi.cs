using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Enums;

namespace VeterinerKlinigiRandevuSistemi.Services;

public class RandevuServisi : IRandevuServisi
{
    private const int KilitZamanAsimiMs = 10000;
    private const int MaksimumNotUzunlugu = 500;
    private readonly ApplicationDbContext _dbContext;

    public RandevuServisi(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>> UygunSaatleriGetirAsync(
        int hizmetId,
        DateOnly tarih,
        int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        var simdi = DateTime.Now;
        var bugun = DateOnly.FromDateTime(simdi);

        if (tarih < bugun)
        {
            return ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>.Hata(
                ServisHataKodu.Dogrulama,
                "Geçmiş bir tarih için uygun saat sorgulanamaz.");
        }

        var hizmet = await _dbContext.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi && h.Klinik.AktifMi, cancellationToken);

        if (hizmet is null)
        {
            return ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>.Hata(
                ServisHataKodu.Dogrulama,
                "Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var uygunVeterinerSorgusu = _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .Where(vh => vh.HizmetId == hizmet.Id
                         && vh.Veteriner.AktifMi
                         && vh.Veteriner.KlinikId == hizmet.KlinikId);

        if (veterinerId.HasValue)
        {
            uygunVeterinerSorgusu = uygunVeterinerSorgusu.Where(vh => vh.VeterinerId == veterinerId.Value);
        }

        var veterinerler = await uygunVeterinerSorgusu
            .Select(vh => new
            {
                vh.Veteriner.Id,
                vh.Veteriner.Unvan,
                vh.Veteriner.Ad,
                vh.Veteriner.Soyad
            })
            .OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .ToListAsync(cancellationToken);

        if (veterinerler.Count == 0)
        {
            if (veterinerId.HasValue)
            {
                return ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>.Hata(
                    ServisHataKodu.Dogrulama,
                    "Seçilen veteriner hekim bu klinikte bu hizmeti vermemektedir.");
            }

            return ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>.Basari(
                Array.Empty<UygunSaatDilimiDto>(),
                "Bu hizmet için aktif veteriner hekim bulunamadı.");
        }

        var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();
        var gun = tarih.DayOfWeek;

        var calismaSaatleri = await _dbContext.CalismaSaatleri
            .AsNoTracking()
            .Where(c => veterinerIdleri.Contains(c.VeterinerId) && c.AktifMi && c.Gun == gun)
            .OrderBy(c => c.BaslangicSaati)
            .ToListAsync(cancellationToken);

        if (calismaSaatleri.Count == 0)
        {
            return ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>.Basari(
                Array.Empty<UygunSaatDilimiDto>(),
                "Seçilen tarihte tanımlı çalışma saati bulunmamaktadır.");
        }

        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var sonrakiGun = tarih < DateOnly.MaxValue ? gunBaslangic.AddDays(1) : (DateTime?)null;

        var doluRandevular = await _dbContext.Randevular
            .AsNoTracking()
            .Where(r => veterinerIdleri.Contains(r.VeterinerId)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && (!sonrakiGun.HasValue || r.BaslangicTarihSaat < sonrakiGun.Value)
                        && r.BitisTarihSaat > gunBaslangic)
            .Select(r => new
            {
                r.VeterinerId,
                r.BaslangicTarihSaat,
                r.BitisTarihSaat
            })
            .ToListAsync(cancellationToken);

        var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);
        var slotAdimi = TimeSpan.FromMinutes(SlotAdimiHesapla(hizmet.SureDakika));
        var klinikAcilis = hizmet.Klinik.AcilisSaati;
        var klinikKapanis = hizmet.Klinik.KapanisSaati;

        var uygunDilimler = new List<UygunSaatDilimiDto>();
        var eklenenAnahtarlar = new HashSet<(int VeterinerId, DateTime Baslangic)>();

        foreach (var vet in veterinerler)
        {
            var vetAdSoyad = string.IsNullOrWhiteSpace(vet.Unvan)
                ? $"{vet.Ad} {vet.Soyad}"
                : $"{vet.Unvan} {vet.Ad} {vet.Soyad}";

            var vetSaatleri = calismaSaatleri.Where(c => c.VeterinerId == vet.Id).ToList();
            var vetDolu = doluRandevular.Where(r => r.VeterinerId == vet.Id).ToList();

            foreach (var vardiya in vetSaatleri)
            {
                var efektifBaslangic = vardiya.BaslangicSaati > klinikAcilis ? vardiya.BaslangicSaati : klinikAcilis;
                var efektifBitis = vardiya.BitisSaati < klinikKapanis ? vardiya.BitisSaati : klinikKapanis;

                if (efektifBitis - efektifBaslangic < hizmetSuresi)
                {
                    continue;
                }

                for (var adaySaat = efektifBaslangic; adaySaat + hizmetSuresi <= efektifBitis; adaySaat += slotAdimi)
                {
                    var adayBaslangic = gunBaslangic.Add(adaySaat);
                    var adayBitis = adayBaslangic.Add(hizmetSuresi);

                    if (adayBaslangic <= simdi)
                    {
                        continue;
                    }

                    var cakisiyorMu = vetDolu.Any(m =>
                        m.BaslangicTarihSaat < adayBitis && m.BitisTarihSaat > adayBaslangic);

                    if (cakisiyorMu)
                    {
                        continue;
                    }

                    if (eklenenAnahtarlar.Add((vet.Id, adayBaslangic)))
                    {
                        uygunDilimler.Add(new UygunSaatDilimiDto
                        {
                            VeterinerId = vet.Id,
                            VeterinerAdSoyad = vetAdSoyad,
                            BaslangicTarihSaat = adayBaslangic,
                            BitisTarihSaat = adayBitis
                        });
                    }
                }
            }
        }

        var sirali = uygunDilimler
            .OrderBy(u => u.BaslangicTarihSaat)
            .ThenBy(u => u.VeterinerAdSoyad)
            .ToList();

        return ServisSonucu<IReadOnlyList<UygunSaatDilimiDto>>.Basari(sirali);
    }

    public Task<bool> CakismaVarMiAsync(
        int veterinerId,
        DateTime baslangicTarihSaat,
        DateTime bitisTarihSaat,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Randevular
            .AsNoTracking()
            .AnyAsync(r => r.VeterinerId == veterinerId
                           && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                           && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value)
                           && r.BaslangicTarihSaat < bitisTarihSaat
                           && r.BitisTarihSaat > baslangicTarihSaat,
                cancellationToken);
    }

    public async Task<ServisSonucu<RandevuOzetDto>> RandevuOlusturAsync(
        string kullaniciId,
        RandevuOlusturIstegi istek,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Yetkisiz,
                "Randevu oluşturmak için giriş yapmalısınız.");
        }

        var aciklama = TemizleNot(istek.Aciklama);
        if (aciklama is not null && aciklama.Length > MaksimumNotUzunlugu)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                $"Randevu açıklaması en fazla {MaksimumNotUzunlugu} karakter olabilir.");
        }

        // Sahiplik kontrolü doğrudan veritabanı sorgusunun içinde yapılır (IDOR ve ID enumeration koruması).
        var evcilHayvan = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(
                e => e.Id == istek.EvcilHayvanId
                     && e.AktifMi
                     && e.EvcilHayvanSahibi.KullaniciId == kullaniciId,
                cancellationToken);

        if (evcilHayvan is null)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Bulunamadi,
                "Seçilen evcil hayvan bulunamadı veya randevu oluşturmaya uygun değil.");
        }

        var hizmet = await _dbContext.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == istek.HizmetId && h.AktifMi && h.Klinik.AktifMi, cancellationToken);

        if (hizmet is null)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Seçilen hizmet bulunamadı veya aktif değil.");
        }

        if (istek.KlinikId.HasValue && hizmet.KlinikId != istek.KlinikId.Value)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Seçilen hizmet belirtilen kliniğe ait değil.");
        }

        var veterinerUygunMu = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .AnyAsync(vh => vh.VeterinerId == istek.VeterinerId
                            && vh.HizmetId == hizmet.Id
                            && vh.Veteriner.AktifMi
                            && vh.Veteriner.KlinikId == hizmet.KlinikId,
                cancellationToken);

        if (!veterinerUygunMu)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Seçilen veteriner hekim bu klinikte bu hizmeti vermemektedir.");
        }

        var baslangic = DakikayaYuvarla(istek.BaslangicTarihSaat);
        if (baslangic <= DateTime.Now)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
        }

        var sureDakika = hizmet.SureDakika;
        if (TimeSpan.FromDays(1) - baslangic.TimeOfDay <= TimeSpan.FromMinutes(sureDakika))
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Randevu bitiş saati aynı gün içinde kalmalıdır.");
        }

        var bitis = baslangic.AddMinutes(sureDakika);

        var baslangicSaat = baslangic.TimeOfDay;
        var bitisSaat = bitis.TimeOfDay;

        if (baslangicSaat < hizmet.Klinik.AcilisSaati || bitisSaat > hizmet.Klinik.KapanisSaati)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                $"Randevu saat aralığı klinik çalışma saatleri ({hizmet.Klinik.AcilisSaati:hh\\:mm} - {hizmet.Klinik.KapanisSaati:hh\\:mm}) dışında kalmaktadır.");
        }

        var calismaSaatindeMi = await _dbContext.CalismaSaatleri
            .AsNoTracking()
            .AnyAsync(c => c.VeterinerId == istek.VeterinerId
                           && c.AktifMi
                           && c.Gun == baslangic.DayOfWeek
                           && c.BaslangicSaati <= baslangicSaat
                           && c.BitisSaati >= bitisSaat,
                cancellationToken);

        if (!calismaSaatindeMi)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Seçilen tarih ve saat aralığı veteriner hekimin çalışma saatleri dışında kalmaktadır.");
        }

        // Eşzamanlı rezervasyon güvenliği: Transaction + SQL Server sp_getapplock + benzersiz indeks.
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvan.Id,
            VeterinerId = istek.VeterinerId,
            HizmetId = hizmet.Id,
            BaslangicTarihSaat = baslangic,
            BitisTarihSaat = bitis,
            SureDakika = sureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            Aciklama = aciklama,
            OlusturulmaTarihi = DateTime.UtcNow
        };

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var kilitSonucu = await VeterinerGunKilidiAlAsync(
                transaction,
                istek.VeterinerId,
                baslangic,
                cancellationToken);

            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return KilitHatasiDondur<RandevuOzetDto>(kilitSonucu);
            }

            var cakismaVar = await CakismaVarMiAsync(
                istek.VeterinerId,
                baslangic,
                bitis,
                haricRandevuId: null,
                cancellationToken);

            if (cakismaVar)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.Cakisma,
                    "Seçilen veteriner hekim için bu saat aralığında çakışan başka bir randevu bulunmaktadır.");
            }

            _dbContext.Randevular.Add(randevu);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return VeritabaniHatasiniSiniflandir<RandevuOzetDto>(ex);
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return SqlHatasiniSiniflandir<RandevuOzetDto>(ex);
        }

        var detay = await RandevuDetayGetirAsync(
            randevu.Id,
            kullaniciId,
            RandevuErisimKapsami.Uye,
            cancellationToken);

        return ServisSonucu<RandevuOzetDto>.Basari(
            detay!,
            "Randevu talebiniz başarıyla oluşturuldu ve onay bekliyor.");
    }

    public async Task<ServisSonucu<RandevuOzetDto>> RandevuOnaylaAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default)
    {
        var temizNot = TemizleNot(durumNotu);
        if (temizNot is not null && temizNot.Length > MaksimumNotUzunlugu)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                $"Durum notu en fazla {MaksimumNotUzunlugu} karakter olabilir.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var randevu = await VeterinerVeyaAdminRandevuBulAsync(
                randevuId,
                islemYapanKullaniciId,
                adminMi,
                cancellationToken);

            if (randevu is null)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.Bulunamadi,
                    "Randevu kaydı bulunamadı.");
            }

            // Tüm randevu durum geçişleri tek bir ortak veteriner-gün kilidiyle serileştirilir (deadlock oluşmaz).
            var kilitSonucu = await VeterinerGunKilidiAlAsync(
                transaction,
                randevu.VeterinerId,
                randevu.BaslangicTarihSaat,
                cancellationToken);

            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return KilitHatasiDondur<RandevuOzetDto>(kilitSonucu);
            }

            await _dbContext.Entry(randevu).ReloadAsync(cancellationToken);
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.GecersizDurumGecisi,
                    "Yalnızca onay bekleyen randevular onaylanabilir.");
            }

            var cakismaVar = await CakismaVarMiAsync(
                randevu.VeterinerId,
                randevu.BaslangicTarihSaat,
                randevu.BitisTarihSaat,
                haricRandevuId: randevu.Id,
                cancellationToken);

            if (cakismaVar)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.Cakisma,
                    "Bu zaman aralığında çakışan başka bir aktif randevu bulunduğu için onaylama yapılamadı.");
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            if (temizNot is not null)
            {
                randevu.DurumNotu = temizNot;
            }
            randevu.GuncellenmeTarihi = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return VeritabaniHatasiniSiniflandir<RandevuOzetDto>(ex);
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return SqlHatasiniSiniflandir<RandevuOzetDto>(ex);
        }

        var detay = await RandevuDetayGetirAsync(
            randevuId,
            islemYapanKullaniciId,
            adminMi ? RandevuErisimKapsami.Admin : RandevuErisimKapsami.Veteriner,
            cancellationToken);

        return ServisSonucu<RandevuOzetDto>.Basari(detay!, "Randevu başarıyla onaylandı.");
    }

    public async Task<ServisSonucu<RandevuOzetDto>> RandevuReddetAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default)
    {
        var temizNot = TemizleNot(durumNotu);
        if (temizNot is not null && temizNot.Length > MaksimumNotUzunlugu)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                $"Durum notu en fazla {MaksimumNotUzunlugu} karakter olabilir.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var randevu = await VeterinerVeyaAdminRandevuBulAsync(
                randevuId,
                islemYapanKullaniciId,
                adminMi,
                cancellationToken);

            if (randevu is null)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.Bulunamadi,
                    "Randevu kaydı bulunamadı.");
            }

            var kilitSonucu = await VeterinerGunKilidiAlAsync(
                transaction,
                randevu.VeterinerId,
                randevu.BaslangicTarihSaat,
                cancellationToken);

            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return KilitHatasiDondur<RandevuOzetDto>(kilitSonucu);
            }

            await _dbContext.Entry(randevu).ReloadAsync(cancellationToken);
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.GecersizDurumGecisi,
                    "Yalnızca onay bekleyen randevular reddedilebilir.");
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            if (temizNot is not null)
            {
                randevu.DurumNotu = temizNot;
            }
            randevu.GuncellenmeTarihi = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return VeritabaniHatasiniSiniflandir<RandevuOzetDto>(ex);
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return SqlHatasiniSiniflandir<RandevuOzetDto>(ex);
        }

        var detay = await RandevuDetayGetirAsync(
            randevuId,
            islemYapanKullaniciId,
            adminMi ? RandevuErisimKapsami.Admin : RandevuErisimKapsami.Veteriner,
            cancellationToken);

        return ServisSonucu<RandevuOzetDto>.Basari(detay!, "Randevu reddedildi.");
    }

    public async Task<ServisSonucu<RandevuOzetDto>> RandevuIptalEtAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default)
    {
        var temizNot = TemizleNot(durumNotu);
        if (temizNot is not null && temizNot.Length > MaksimumNotUzunlugu)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                $"Durum notu en fazla {MaksimumNotUzunlugu} karakter olabilir.");
        }

        if (!adminMi && string.IsNullOrWhiteSpace(islemYapanKullaniciId))
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Bulunamadi,
                "Randevu kaydı bulunamadı.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var sorgu = _dbContext.Randevular.Where(r => r.Id == randevuId);
            if (!adminMi)
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan.EvcilHayvanSahibi.KullaniciId == islemYapanKullaniciId);
            }

            var randevu = await sorgu.FirstOrDefaultAsync(cancellationToken);
            if (randevu is null)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.Bulunamadi,
                    "Randevu kaydı bulunamadı.");
            }

            var kilitSonucu = await VeterinerGunKilidiAlAsync(
                transaction,
                randevu.VeterinerId,
                randevu.BaslangicTarihSaat,
                cancellationToken);

            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return KilitHatasiDondur<RandevuOzetDto>(kilitSonucu);
            }

            await _dbContext.Entry(randevu).ReloadAsync(cancellationToken);

            if (adminMi)
            {
                if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                {
                    await GuvenliRollbackAsync(transaction);
                    return ServisSonucu<RandevuOzetDto>.Hata(
                        ServisHataKodu.GecersizDurumGecisi,
                        "Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
                }
            }
            else
            {
                if (randevu.Durum != RandevuDurumu.Bekliyor)
                {
                    await GuvenliRollbackAsync(transaction);
                    return ServisSonucu<RandevuOzetDto>.Hata(
                        ServisHataKodu.GecersizDurumGecisi,
                        "Üyeler yalnızca onay bekleyen randevularını iptal edebilir.");
                }
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            if (temizNot is not null)
            {
                randevu.DurumNotu = temizNot;
            }
            randevu.GuncellenmeTarihi = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return VeritabaniHatasiniSiniflandir<RandevuOzetDto>(ex);
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return SqlHatasiniSiniflandir<RandevuOzetDto>(ex);
        }

        var detay = await RandevuDetayGetirAsync(
            randevuId,
            islemYapanKullaniciId,
            adminMi ? RandevuErisimKapsami.Admin : RandevuErisimKapsami.Uye,
            cancellationToken);

        return ServisSonucu<RandevuOzetDto>.Basari(detay!, "Randevu iptal edildi.");
    }

    public async Task<ServisSonucu<RandevuOzetDto>> RandevuTamamlaAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        string? durumNotu = null,
        CancellationToken cancellationToken = default)
    {
        var temizNot = TemizleNot(durumNotu);
        if (temizNot is not null && temizNot.Length > MaksimumNotUzunlugu)
        {
            return ServisSonucu<RandevuOzetDto>.Hata(
                ServisHataKodu.Dogrulama,
                $"Durum notu en fazla {MaksimumNotUzunlugu} karakter olabilir.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var randevu = await VeterinerVeyaAdminRandevuBulAsync(
                randevuId,
                islemYapanKullaniciId,
                adminMi,
                cancellationToken);

            if (randevu is null)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.Bulunamadi,
                    "Randevu kaydı bulunamadı.");
            }

            var kilitSonucu = await VeterinerGunKilidiAlAsync(
                transaction,
                randevu.VeterinerId,
                randevu.BaslangicTarihSaat,
                cancellationToken);

            if (kilitSonucu < 0)
            {
                await GuvenliRollbackAsync(transaction);
                return KilitHatasiDondur<RandevuOzetDto>(kilitSonucu);
            }

            await _dbContext.Entry(randevu).ReloadAsync(cancellationToken);
            if (randevu.Durum != RandevuDurumu.Onaylandi)
            {
                await GuvenliRollbackAsync(transaction);
                return ServisSonucu<RandevuOzetDto>.Hata(
                    ServisHataKodu.GecersizDurumGecisi,
                    "Yalnızca onaylanmış randevular tamamlandı olarak işaretlenebilir.");
            }

            randevu.Durum = RandevuDurumu.Tamamlandi;
            if (temizNot is not null)
            {
                randevu.DurumNotu = temizNot;
            }
            randevu.GuncellenmeTarihi = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return VeritabaniHatasiniSiniflandir<RandevuOzetDto>(ex);
        }
        catch (SqlException ex)
        {
            await GuvenliRollbackAsync(transaction);
            return SqlHatasiniSiniflandir<RandevuOzetDto>(ex);
        }

        var detay = await RandevuDetayGetirAsync(
            randevuId,
            islemYapanKullaniciId,
            adminMi ? RandevuErisimKapsami.Admin : RandevuErisimKapsami.Veteriner,
            cancellationToken);

        return ServisSonucu<RandevuOzetDto>.Basari(detay!, "Randevu tamamlandı olarak işaretlendi.");
    }

    public async Task<IReadOnlyList<RandevuOzetDto>> RandevulariListeleAsync(
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        RandevuDurumu? durumFiltresi = null,
        int? veterinerIdFiltresi = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = KapsamliRandevuSorgusu(kullaniciId, kapsam);

        if (durumFiltresi.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durumFiltresi.Value);
        }

        if (kapsam == RandevuErisimKapsami.Admin && veterinerIdFiltresi.HasValue)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerIdFiltresi.Value);
        }

        return await ProjeksiyonUygula(sorgu)
            .OrderByDescending(r => r.BaslangicTarihSaat)
            .ToListAsync(cancellationToken);
    }

    public Task<RandevuOzetDto?> RandevuDetayGetirAsync(
        int randevuId,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        CancellationToken cancellationToken = default)
    {
        var sorgu = KapsamliRandevuSorgusu(kullaniciId, kapsam)
            .Where(r => r.Id == randevuId);

        return ProjeksiyonUygula(sorgu).FirstOrDefaultAsync(cancellationToken);
    }

    public static ServisSonucu<T> SqlHataKodunuSiniflandir<T>(int sqlHataKodu)
    {
        return sqlHataKodu switch
        {
            2601 or 2627 => ServisSonucu<T>.Hata(
                ServisHataKodu.Cakisma,
                "Seçilen saat aralığı başka bir rezervasyon tarafından alındı. Lütfen farklı bir saat seçin."),

            1205 => ServisSonucu<T>.Hata(
                ServisHataKodu.GeciciHata,
                "Eşzamanlı işlem yoğunluğu nedeniyle işlem tamamlanamadı. Lütfen tekrar deneyin."),

            -2 or 1222 => ServisSonucu<T>.Hata(
                ServisHataKodu.GeciciHata,
                "Veritabanı işlemi zaman aşımına uğradı. Lütfen tekrar deneyin."),

            -1 or 2 or 53 or 64 or 233 or 4060 or 10053 or 10054 or 10060 or 10928 or 10929 or 40197 or 40501 or 40613 or 49918 or 49919 or 49920 => ServisSonucu<T>.Hata(
                ServisHataKodu.GeciciHata,
                "Veritabanı bağlantısında geçici bir sorun oluştu. Lütfen kısa süre sonra tekrar deneyin."),

            _ => ServisSonucu<T>.Hata(
                ServisHataKodu.VeritabaniHatasi,
                "İşlem sırasında beklenmeyen bir veritabanı hatası oluştu. Lütfen bilgilerinizi kontrol edip tekrar deneyin.")
        };
    }

    public static ServisSonucu<T> KilitHatasiDondur<T>(int kilitSonucKodu)
    {
        return kilitSonucKodu switch
        {
            -1 => ServisSonucu<T>.Hata(
                ServisHataKodu.GeciciHata,
                "Yoğunluk nedeniyle işlem kilidi zaman aşımına uğradı. Lütfen tekrar deneyin."),

            -3 => ServisSonucu<T>.Hata(
                ServisHataKodu.GeciciHata,
                "Eşzamanlı işlem çakışması nedeniyle işlem tamamlanamadı. Lütfen tekrar deneyin."),

            _ => ServisSonucu<T>.Hata(
                ServisHataKodu.VeritabaniHatasi,
                "İşlem kilidi alınamadı. Lütfen tekrar deneyin.")
        };
    }

    private static ServisSonucu<T> VeritabaniHatasiniSiniflandir<T>(DbUpdateException exception)
    {
        if (SqlExceptionBul(exception) is { } sqlException)
        {
            return SqlHataKodunuSiniflandir<T>(sqlException.Number);
        }

        return ServisSonucu<T>.Hata(
            ServisHataKodu.VeritabaniHatasi,
            "İşlem sırasında beklenmeyen bir veritabanı hatası oluştu. Lütfen bilgilerinizi kontrol edip tekrar deneyin.");
    }

    private static ServisSonucu<T> SqlHatasiniSiniflandir<T>(SqlException exception)
    {
        return SqlHataKodunuSiniflandir<T>(exception.Number);
    }

    private static SqlException? SqlExceptionBul(Exception? exception)
    {
        while (exception is not null)
        {
            if (exception is SqlException sqlEx)
            {
                return sqlEx;
            }
            exception = exception.InnerException;
        }

        return null;
    }

    private static async Task GuvenliRollbackAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch (SqlException)
        {
            // Bağlantı veya transaction sunucu tarafında zaten sonlandırıldıysa sessizce yutulur.
        }
        catch (InvalidOperationException)
        {
            // Transaction zaten tamamlanmış/kapanmış olabilir.
        }
    }

    private IQueryable<Randevu> KapsamliRandevuSorgusu(string kullaniciId, RandevuErisimKapsami kapsam)
    {
        var temel = _dbContext.Randevular.AsNoTracking();

        if (kapsam == RandevuErisimKapsami.Admin)
        {
            return temel;
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return temel.Where(_ => false);
        }

        return kapsam switch
        {
            RandevuErisimKapsami.Veteriner => temel.Where(r => r.Veteriner.KullaniciId == kullaniciId),
            _ => temel.Where(r => r.EvcilHayvan.EvcilHayvanSahibi.KullaniciId == kullaniciId)
        };
    }

    private Task<Randevu?> VeterinerVeyaAdminRandevuBulAsync(
        int randevuId,
        string islemYapanKullaniciId,
        bool adminMi,
        CancellationToken cancellationToken)
    {
        if (!adminMi && string.IsNullOrWhiteSpace(islemYapanKullaniciId))
        {
            return Task.FromResult<Randevu?>(null);
        }

        var sorgu = _dbContext.Randevular.Where(r => r.Id == randevuId);
        if (!adminMi)
        {
            sorgu = sorgu.Where(r => r.Veteriner.KullaniciId == islemYapanKullaniciId);
        }

        return sorgu.FirstOrDefaultAsync(cancellationToken);
    }

    private static IQueryable<RandevuOzetDto> ProjeksiyonUygula(IQueryable<Randevu> sorgu)
    {
        return sorgu.Select(r => new RandevuOzetDto
        {
            Id = r.Id,
            EvcilHayvanId = r.EvcilHayvanId,
            EvcilHayvanAd = r.EvcilHayvan.Ad,
            EvcilHayvanTur = r.EvcilHayvan.Tur,
            SahipAdSoyad = r.EvcilHayvan.EvcilHayvanSahibi.Ad + " " + r.EvcilHayvan.EvcilHayvanSahibi.Soyad,
            SahipTelefon = r.EvcilHayvan.EvcilHayvanSahibi.Telefon,
            KlinikId = r.Hizmet.KlinikId,
            KlinikAd = r.Hizmet.Klinik.Ad,
            HizmetId = r.HizmetId,
            HizmetAd = r.Hizmet.Ad,
            VeterinerId = r.VeterinerId,
            VeterinerAdSoyad = string.IsNullOrWhiteSpace(r.Veteriner.Unvan)
                ? r.Veteriner.Ad + " " + r.Veteriner.Soyad
                : r.Veteriner.Unvan + " " + r.Veteriner.Ad + " " + r.Veteriner.Soyad,
            BaslangicTarihSaat = r.BaslangicTarihSaat,
            BitisTarihSaat = r.BitisTarihSaat,
            SureDakika = r.SureDakika,
            Ucret = r.Ucret,
            Durum = r.Durum,
            Aciklama = r.Aciklama,
            DurumNotu = r.DurumNotu,
            OlusturulmaTarihi = r.OlusturulmaTarihi,
            GuncellenmeTarihi = r.GuncellenmeTarihi,
            MuayeneNotuId = r.MuayeneNotu != null ? r.MuayeneNotu.Id : null
        });
    }

    private async Task<int> VeterinerGunKilidiAlAsync(
        IDbContextTransaction transaction,
        int veterinerId,
        DateTime baslangicTarihSaat,
        CancellationToken cancellationToken)
    {
        var tarihAnahtari = baslangicTarihSaat.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var kilitKaynagi = $"Randevu:Vet:{veterinerId}:{tarihAnahtari}";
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

    private static int SlotAdimiHesapla(int sureDakika)
    {
        if (sureDakika <= 30)
        {
            return sureDakika;
        }

        if (sureDakika % 30 == 0)
        {
            return 30;
        }

        if (sureDakika % 15 == 0)
        {
            return 15;
        }

        return sureDakika;
    }

    private static DateTime DakikayaYuvarla(DateTime tarihSaat)
    {
        return new DateTime(
            tarihSaat.Year,
            tarihSaat.Month,
            tarihSaat.Day,
            tarihSaat.Hour,
            tarihSaat.Minute,
            0,
            DateTimeKind.Unspecified);
    }

    private static string? TemizleNot(string? notMetni)
    {
        return string.IsNullOrWhiteSpace(notMetni) ? null : notMetni.Trim();
    }
}
