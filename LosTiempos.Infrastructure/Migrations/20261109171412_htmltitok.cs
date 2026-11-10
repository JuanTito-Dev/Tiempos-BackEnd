using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class htmltitok : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoHtml",
                table: "Reels",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoHtml",
                table: "Reels");
        }
    }
}
