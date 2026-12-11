using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class McpErisimAnahtari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "McpErisimAnahtarlari",
                columns: table => new
                {
                    UyeId = table.Column<string>(type: "TEXT", nullable: false),
                    AnahtarOzeti = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SonKullanmaZamaniUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_McpErisimAnahtarlari", x => x.UyeId);
                    table.ForeignKey(
                        name: "FK_McpErisimAnahtarlari_AspNetUsers_UyeId",
                        column: x => x.UyeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_McpErisimAnahtarlari_AnahtarOzeti",
                table: "McpErisimAnahtarlari",
                column: "AnahtarOzeti",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "McpErisimAnahtarlari");
        }
    }
}
