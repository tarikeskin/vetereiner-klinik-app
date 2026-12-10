using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class CalismaProgrami : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KlinikGunleri",
                columns: table => new
                {
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    Acilis = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Kapanis = table.Column<TimeOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlinikGunleri", x => x.Gun);
                });

            migrationBuilder.CreateTable(
                name: "Veterinerler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Uzmanlik = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veterinerler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HizmetSaatleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    Baslangic = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Bitis = table.Column<TimeOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HizmetSaatleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HizmetSaatleri_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HizmetSaatleri_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "KlinikGunleri",
                columns: new[] { "Gun", "Acilis", "Kapanis" },
                values: new object[,]
                {
                    { 1, new TimeOnly(9, 0, 0), new TimeOnly(18, 0, 0) },
                    { 2, new TimeOnly(9, 0, 0), new TimeOnly(18, 0, 0) },
                    { 3, new TimeOnly(9, 0, 0), new TimeOnly(18, 0, 0) },
                    { 4, new TimeOnly(9, 0, 0), new TimeOnly(18, 0, 0) },
                    { 5, new TimeOnly(9, 0, 0), new TimeOnly(18, 0, 0) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_HizmetSaatleri_HizmetId",
                table: "HizmetSaatleri",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_HizmetSaatleri_VeterinerId",
                table: "HizmetSaatleri",
                column: "VeterinerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HizmetSaatleri");

            migrationBuilder.DropTable(
                name: "KlinikGunleri");

            migrationBuilder.DropTable(
                name: "Veterinerler");
        }
    }
}
