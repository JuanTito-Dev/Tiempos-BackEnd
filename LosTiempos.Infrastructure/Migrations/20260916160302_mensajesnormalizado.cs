using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class mensajesnormalizado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MessageChats_UserName",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "AvatarColor",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "UserName",
                table: "MessageChats");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarColor",
                table: "MessageChats",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserName",
                table: "MessageChats",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_MessageChats_UserName",
                table: "MessageChats",
                column: "UserName");
        }
    }
}
