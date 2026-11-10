using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class htmltitokarreglo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Link",
                table: "Reels");

            migrationBuilder.DropColumn(
                name: "PortadaUrl",
                table: "Reels");

            migrationBuilder.DropColumn(
                name: "TiktokVideoId",
                table: "Reels");

            migrationBuilder.DropColumn(
                name: "Titulo",
                table: "Reels");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Link",
                table: "Reels",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PortadaUrl",
                table: "Reels",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TiktokVideoId",
                table: "Reels",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Titulo",
                table: "Reels",
                type: "text",
                nullable: false,
                defaultValue: "");
        }
    }
}
