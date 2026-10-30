using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAvatarColor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarColor",
                table: "User",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedMessage",
                table: "MessageChats",
                type: "text",
                nullable: false,
                computedColumnSql: "UPPER(\"Message\")",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_MessageChats_NormalizedMessage",
                table: "MessageChats",
                column: "NormalizedMessage");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MessageChats_NormalizedMessage",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "NormalizedMessage",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "AvatarColor",
                table: "User");
        }
    }
}
