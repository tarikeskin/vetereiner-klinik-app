using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikTakip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OkunanHatirlatmaBaslangici",
                table: "Randevular",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TalepZamani",
                table: "Randevular",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Alerjiler",
                table: "EvcilHayvanlar",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DuzenliIlaclar",
                table: "EvcilHayvanlar",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "OkunanHatirlatmaTarihi",
                table: "AsiKayitlari",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EvcilHayvanFotograflari",
                columns: table => new
                {
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    IcerikTuru = table.Column<string>(type: "TEXT", nullable: false),
                    Veri = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanFotograflari", x => x.EvcilHayvanId);
                    table.ForeignKey(
                        name: "FK_EvcilHayvanFotograflari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RandevuHazirlikMaddeleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RandevuId = table.Column<int>(type: "INTEGER", nullable: false),
                    Metin = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Tamamlandi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RandevuHazirlikMaddeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RandevuHazirlikMaddeleri_Randevular_RandevuId",
                        column: x => x.RandevuId,
                        principalTable: "Randevular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RandevuHazirlikMaddeleri_RandevuId",
                table: "RandevuHazirlikMaddeleri",
                column: "RandevuId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvcilHayvanFotograflari");

            migrationBuilder.DropTable(
                name: "RandevuHazirlikMaddeleri");

            migrationBuilder.DropColumn(
                name: "OkunanHatirlatmaBaslangici",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "TalepZamani",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "Alerjiler",
                table: "EvcilHayvanlar");

            migrationBuilder.DropColumn(
                name: "DuzenliIlaclar",
                table: "EvcilHayvanlar");

            migrationBuilder.DropColumn(
                name: "OkunanHatirlatmaTarihi",
                table: "AsiKayitlari");
        }
    }
}
