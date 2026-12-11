using Microsoft.AspNetCore.Identity;
using VeterinerKlinigiRandevuSistemi.Models.Identity;

namespace VeterinerKlinigiRandevuSistemi.Data;

public static class IdentitySeed
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");

        // 1. Rolleri idempotent olarak oluştur
        foreach (var rol in Roller.TumRoller)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!await roleManager.RoleExistsAsync(rol))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(rol));
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"'{rol}' rolü oluşturulamadı: {errors}");
                }

                logger.LogInformation("Identity rolü oluşturuldu: {Rol}", rol);
            }
        }

        // 2. İsteğe bağlı Admin seed işlemi: yalnızca User Secrets / ortam değişkeni tanımlıysa çalışır.
        // Kaynak kodda gerçek veya varsayılan parola bulundurulmaz ve üretilmez.
        var adminEmail = configuration["SeedAdmin:Email"]?.Trim();
        var adminPassword = configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogInformation(
                "SeedAdmin:Email veya SeedAdmin:Password yapılandırılmadı; başlangıç Admin hesabı oluşturulmadı.");
            return;
        }

        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin is null)
        {
            var adminAd = string.IsNullOrWhiteSpace(configuration["SeedAdmin:Ad"])
                ? "Sistem"
                : configuration["SeedAdmin:Ad"]!.Trim();
            var adminSoyad = string.IsNullOrWhiteSpace(configuration["SeedAdmin:Soyad"])
                ? "Yöneticisi"
                : configuration["SeedAdmin:Soyad"]!.Trim();

            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                Ad = adminAd,
                Soyad = adminSoyad
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                logger.LogWarning("Başlangıç Admin hesabı oluşturulamadı ({Email}): {Errors}", adminEmail, errors);
                return;
            }

            var roleAddResult = await userManager.AddToRoleAsync(adminUser, Roller.Admin);
            if (!roleAddResult.Succeeded)
            {
                var errors = string.Join("; ", roleAddResult.Errors.Select(e => e.Description));
                logger.LogWarning("Başlangıç Admin hesabına Admin rolü atanamadı ({Email}): {Errors}", adminEmail, errors);
                return;
            }

            logger.LogInformation("Başlangıç Admin hesabı güvenli yapılandırma ile oluşturuldu: {Email}", adminEmail);
        }
        else if (!await userManager.IsInRoleAsync(existingAdmin, Roller.Admin))
        {
            var roleAddResult = await userManager.AddToRoleAsync(existingAdmin, Roller.Admin);
            if (roleAddResult.Succeeded)
            {
                logger.LogInformation("Mevcut kullanıcıya Admin rolü atandı: {Email}", adminEmail);
            }
        }
    }
}
