using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updateUsuariouardar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_User_Email",
                table: "User");

            migrationBuilder.CreateIndex(
                name: "uniqueEmailUser",
                table: "User",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "uniqueEmailUser",
                table: "User");

            migrationBuilder.CreateIndex(
                name: "IX_User_Email",
                table: "User",
                column: "Email");
        }
    }
}
