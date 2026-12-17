using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using Microsoft.OpenApi;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Mcp;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Veritabanı bağlantı dizesi ('ConnectionStrings:DefaultConnection') tanımlı değil. " +
        "Geliştirme ortamında .NET User Secrets veya ortam değişkeni üzerinden yapılandırın.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<TurkishIdentityErrorDescriber>();

// Pasifleştirme, rol değişikliği ve şifre sıfırlama sonrasında mevcut Cookie oturumlarını anında geçersiz kıl.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "VeterinerKlinigi.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);

    options.Events.OnValidatePrincipal = async context =>
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal is null)
        {
            return;
        }

        var userManager = context.HttpContext.RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.GetUserAsync(context.Principal);

        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };

    options.Events.OnRedirectToLogin = async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new ApiHataYanitiDto
            {
                DurumKodu = StatusCodes.Status401Unauthorized,
                HataKodu = nameof(ServisHataKodu.Yetkisiz),
                Mesaj = "Bu API kaynağına erişmek için oturum açmalısınız."
            }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            return;
        }

        context.Response.Redirect(context.RedirectUri);
    };

    options.Events.OnRedirectToAccessDenied = async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new ApiHataYanitiDto
            {
                DurumKodu = StatusCodes.Status403Forbidden,
                HataKodu = nameof(ServisHataKodu.Yetkisiz),
                Mesaj = "Bu işlem için yetkiniz bulunmamaktadır."
            }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            return;
        }

        context.Response.Redirect(context.RedirectUri);
    };
});

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerAuthenticationHandler>(
        McpBearerAuthenticationHandler.SemaAdi,
        _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(YetkiPolitikalari.SadeceAdmin, policy =>
        policy.RequireRole(Roller.Admin));

    options.AddPolicy(YetkiPolitikalari.VeterinerVeyaAdmin, policy =>
        policy.RequireRole(Roller.Veteriner, Roller.Admin));

    options.AddPolicy(YetkiPolitikalari.SadeceUye, policy =>
        policy.RequireRole(Roller.Uye));

    options.AddPolicy(YetkiPolitikalari.GirisYapmisKullanici, policy =>
        policy.RequireAuthenticatedUser());

    options.AddPolicy(YetkiPolitikalari.McpErisim, policy =>
        policy.AddAuthenticationSchemes(McpBearerAuthenticationHandler.SemaAdi)
            .RequireAuthenticatedUser()
            .RequireRole(Roller.Admin, Roller.Veteriner, Roller.Uye));

    options.AddPolicy(YetkiPolitikalari.McpSadeceUye, policy =>
        policy.AddAuthenticationSchemes(McpBearerAuthenticationHandler.SemaAdi)
            .RequireAuthenticatedUser()
            .RequireRole(Roller.Uye)
            .RequireAssertion(context =>
                !context.User.IsInRole(Roller.Admin) && !context.User.IsInRole(Roller.Veteriner)));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddHostedService<IdentitySeedHostedService>();
builder.Services.AddHostedService<DemoVeriSeedHostedService>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IAsiTakvimiServisi, AsiTakvimiServisi>();
builder.Services.AddScoped<IMcpTokenServisi, McpTokenServisi>();
builder.Services.AddScoped<VeterinerKlinigiMcpTools>();
builder.Services.AddScoped<IAsistanServisi, AsistanServisi>();

builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation
        {
            Name = "VeterinerKlinigiMcpServer",
            Version = "1.0.0"
        };
    })
    .WithHttpTransport()
    .AddAuthorizationFilters()
    .WithToolsFromAssembly();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new EsnekOndalikModelBinderProvider());
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Veteriner Kliniği Randevu ve Hasta Takip Sistemi API",
            Version = "v1",
            Description = "Klinik, veteriner, aşı takvimi, randevu ve raporlama REST API uçları. Cookie Authentication ile korunan POST istekleri için önce /Account/Login ile oturum açın, GET /api/guvenlik/antiforgery-token ile token alın ve Authorize menüsünden X-CSRF-TOKEN başlığına girin."
        });

        options.AddSecurityDefinition("CsrfToken", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = "X-CSRF-TOKEN",
            Description = "GET /api/guvenlik/antiforgery-token yanıtındaki requestToken değeri"
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("CsrfToken", document)] = []
        });
    });
}
builder.Services.Configure<WebEncoderOptions>(options =>
{
    options.TextEncoderSettings = new TextEncoderSettings(
        UnicodeRanges.BasicLatin,
        UnicodeRanges.Latin1Supplement,
        UnicodeRanges.LatinExtendedA);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Veteriner Kliniği API v1");
        options.DocumentTitle = "Veteriner Kliniği API - Swagger";
        options.UseRequestInterceptor("(req) => { req.credentials = 'include'; const m = (req.method || 'GET').toUpperCase(); if (m !== 'GET' && m !== 'HEAD' && m !== 'OPTIONS') { const hasCsrf = Object.keys(req.headers || {}).some(k => k.toLowerCase() === 'x-csrf-token' && req.headers[k]); if (!hasCsrf) { return fetch('/api/guvenlik/antiforgery-token', { credentials: 'include' }).then(r => r.ok ? r.json() : null).then(d => { if (d && d.requestToken) { req.headers = req.headers || {}; req.headers['X-CSRF-TOKEN'] = d.requestToken; } return req; }); } } return req; }");
    });
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapMcp("/mcp").RequireAuthorization(YetkiPolitikalari.McpErisim);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
