using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigiRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvcilHayvanSahipleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Ad = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Eposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Adres = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanSahipleri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Klinikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Adres = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Eposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AcilisSaati = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    KapanisSaati = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    CalismaGunleri = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Klinikler", x => x.Id);
                    table.CheckConstraint("CK_Klinikler_CalismaSaatleri", "[KapanisSaati] > [AcilisSaati]");
                });

            migrationBuilder.CreateTable(
                name: "Uzmanliklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uzmanliklar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EvcilHayvanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvcilHayvanSahibiId = table.Column<int>(type: "int", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Irk = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DogumTarihi = table.Column<DateTime>(type: "date", nullable: false),
                    KiloKg = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    FotografYolu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanlar", x => x.Id);
                    table.CheckConstraint("CK_EvcilHayvanlar_KiloKg", "[KiloKg] > 0");
                    table.ForeignKey(
                        name: "FK_EvcilHayvanlar_EvcilHayvanSahipleri_EvcilHayvanSahibiId",
                        column: x => x.EvcilHayvanSahibiId,
                        principalTable: "EvcilHayvanSahipleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KlinikId = table.Column<int>(type: "int", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SureDakika = table.Column<int>(type: "int", nullable: false),
                    Ucret = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                    table.CheckConstraint("CK_Hizmetler_SureDakika", "[SureDakika] >= 5 AND [SureDakika] <= 480");
                    table.CheckConstraint("CK_Hizmetler_Ucret", "[Ucret] >= 0");
                    table.ForeignKey(
                        name: "FK_Hizmetler_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Veterinerler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KlinikId = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Ad = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Unvan = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Eposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LisansNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veterinerler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Veterinerler_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AsiKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    AsiAdi = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    YapildigiTarih = table.Column<DateTime>(type: "date", nullable: false),
                    SonrakiDozTarihi = table.Column<DateTime>(type: "date", nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsiKayitlari", x => x.Id);
                    table.CheckConstraint("CK_AsiKayitlari_SonrakiDoz", "[SonrakiDozTarihi] IS NULL OR [SonrakiDozTarihi] >= [YapildigiTarih]");
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CalismaSaatleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeterinerId = table.Column<int>(type: "int", nullable: false),
                    Gun = table.Column<int>(type: "int", nullable: false),
                    BaslangicSaati = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    BitisSaati = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalismaSaatleri", x => x.Id);
                    table.CheckConstraint("CK_CalismaSaatleri_SaatAraligi", "[BitisSaati] > [BaslangicSaati]");
                    table.ForeignKey(
                        name: "FK_CalismaSaatleri_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    VeterinerId = table.Column<int>(type: "int", nullable: false),
                    HizmetId = table.Column<int>(type: "int", nullable: false),
                    BaslangicTarihSaat = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    BitisTarihSaat = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SureDakika = table.Column<int>(type: "int", nullable: false),
                    Ucret = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DurumNotu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    GuncellenmeTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                    table.CheckConstraint("CK_Randevular_SureDakika", "[SureDakika] >= 5 AND [SureDakika] <= 480");
                    table.CheckConstraint("CK_Randevular_TarihAraligi", "[BitisTarihSaat] > [BaslangicTarihSaat]");
                    table.CheckConstraint("CK_Randevular_Ucret", "[Ucret] >= 0");
                    table.ForeignKey(
                        name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerHizmetler",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "int", nullable: false),
                    HizmetId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHizmetler", x => new { x.VeterinerId, x.HizmetId });
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetler_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetler_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerUzmanliklar",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "int", nullable: false),
                    UzmanlikId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerUzmanliklar", x => new { x.VeterinerId, x.UzmanlikId });
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklar_Uzmanliklar_UzmanlikId",
                        column: x => x.UzmanlikId,
                        principalTable: "Uzmanliklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklar_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MuayeneNotlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RandevuId = table.Column<int>(type: "int", nullable: false),
                    Tani = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Tedavi = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Recete = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    HekimNotu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    GuncellenmeTarihi = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MuayeneNotlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MuayeneNotlari_Randevular_RandevuId",
                        column: x => x.RandevuId,
                        principalTable: "Randevular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId_YapildigiTarih",
                table: "AsiKayitlari",
                columns: new[] { "EvcilHayvanId", "YapildigiTarih" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_SonrakiDozTarihi",
                table: "AsiKayitlari",
                column: "SonrakiDozTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_CalismaSaatleri_VeterinerId_Gun",
                table: "CalismaSaatleri",
                columns: new[] { "VeterinerId", "Gun" });

            migrationBuilder.CreateIndex(
                name: "IX_CalismaSaatleri_VeterinerId_Gun_BaslangicSaati_BitisSaati",
                table: "CalismaSaatleri",
                columns: new[] { "VeterinerId", "Gun", "BaslangicSaati", "BitisSaati" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanlar_EvcilHayvanSahibiId_Ad",
                table: "EvcilHayvanlar",
                columns: new[] { "EvcilHayvanSahibiId", "Ad" });

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanSahipleri_Eposta",
                table: "EvcilHayvanSahipleri",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanSahipleri_KullaniciId",
                table: "EvcilHayvanSahipleri",
                column: "KullaniciId",
                unique: true,
                filter: "[KullaniciId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_KlinikId_Ad",
                table: "Hizmetler",
                columns: new[] { "KlinikId", "Ad" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Klinikler_Ad",
                table: "Klinikler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneNotlari_RandevuId",
                table: "MuayeneNotlari",
                column: "RandevuId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_EvcilHayvanId_BaslangicTarihSaat",
                table: "Randevular",
                columns: new[] { "EvcilHayvanId", "BaslangicTarihSaat" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_HizmetId_Durum",
                table: "Randevular",
                columns: new[] { "HizmetId", "Durum" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_Veteriner_TarihAraligi",
                table: "Randevular",
                columns: new[] { "VeterinerId", "BaslangicTarihSaat", "BitisTarihSaat" });

            migrationBuilder.CreateIndex(
                name: "UX_Randevular_Veteriner_AktifBaslangic",
                table: "Randevular",
                columns: new[] { "VeterinerId", "BaslangicTarihSaat" },
                unique: true,
                filter: "[Durum] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Uzmanliklar_Ad",
                table: "Uzmanliklar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHizmetler_HizmetId",
                table: "VeterinerHizmetler",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_Eposta",
                table: "Veterinerler",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KlinikId",
                table: "Veterinerler",
                column: "KlinikId");

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId",
                unique: true,
                filter: "[KullaniciId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_LisansNo",
                table: "Veterinerler",
                column: "LisansNo",
                unique: true,
                filter: "[LisansNo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerUzmanliklar_UzmanlikId",
                table: "VeterinerUzmanliklar",
                column: "UzmanlikId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsiKayitlari");

            migrationBuilder.DropTable(
                name: "CalismaSaatleri");

            migrationBuilder.DropTable(
                name: "MuayeneNotlari");

            migrationBuilder.DropTable(
                name: "VeterinerHizmetler");

            migrationBuilder.DropTable(
                name: "VeterinerUzmanliklar");

            migrationBuilder.DropTable(
                name: "Randevular");

            migrationBuilder.DropTable(
                name: "Uzmanliklar");

            migrationBuilder.DropTable(
                name: "EvcilHayvanlar");

            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropTable(
                name: "Veterinerler");

            migrationBuilder.DropTable(
                name: "EvcilHayvanSahipleri");

            migrationBuilder.DropTable(
                name: "Klinikler");
        }
    }
}
