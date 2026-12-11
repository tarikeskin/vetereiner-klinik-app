using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class RandevuBildirimleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RandevuBildirimleri",
                columns: table => new
                {
                    RandevuId = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusmaZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Okundu = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RandevuBildirimleri", x => new { x.RandevuId, x.Durum });
                    table.ForeignKey(
                        name: "FK_RandevuBildirimleri_Randevular_RandevuId",
                        column: x => x.RandevuId,
                        principalTable: "Randevular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO "RandevuBildirimleri" ("RandevuId", "Durum", "OlusmaZamani", "Okundu")
                SELECT "Id", "Durum", COALESCE("TamamlanmaZamani", "Baslangic"), "TamamlanmaBildirimiOkundu"
                FROM "Randevular"
                WHERE "Durum" = 3;
                """);

            migrationBuilder.Sql("ALTER TABLE \"Randevular\" DROP COLUMN \"TamamlanmaBildirimiOkundu\";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "TamamlanmaBildirimiOkundu",
                table: "Randevular",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE "Randevular"
                SET "TamamlanmaBildirimiOkundu" = COALESCE((
                    SELECT "Okundu"
                    FROM "RandevuBildirimleri"
                    WHERE "RandevuId" = "Randevular"."Id" AND "Durum" = 3
                ), 0)
                WHERE "Durum" = 3;
                """);

            migrationBuilder.DropTable(name: "RandevuBildirimleri");
        }
    }
}
