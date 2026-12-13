using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class KisiselMcpAnahtari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "McpAnahtarHash",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "McpAnahtarTarihi",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_McpAnahtarHash",
                table: "AspNetUsers",
                column: "McpAnahtarHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_McpAnahtarHash",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "McpAnahtarHash",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "McpAnahtarTarihi",
                table: "AspNetUsers");
        }
    }
}
