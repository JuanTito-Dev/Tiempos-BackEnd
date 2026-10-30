using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class chatmessageentidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fx_user_chats",
                table: "MessageChats");

            migrationBuilder.DropIndex(
                name: "IX_MessageChats_NormalizedMessage",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "NormalizedMessage",
                table: "MessageChats");

            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                table: "MessageChats",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(256)");

            migrationBuilder.AlterColumn<string>(
                name: "Message",
                table: "MessageChats",
                type: "character varying(10000)",
                maxLength: 10000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "AvatarColor",
                table: "MessageChats",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "MessageChats",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_MessageChats_Message",
                table: "MessageChats",
                column: "Message");

            migrationBuilder.CreateIndex(
                name: "IX_MessageChats_UserId",
                table: "MessageChats",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "fx_user_chats",
                table: "MessageChats",
                column: "UserId",
                principalTable: "User",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fx_user_chats",
                table: "MessageChats");

            migrationBuilder.DropIndex(
                name: "IX_MessageChats_Message",
                table: "MessageChats");

            migrationBuilder.DropIndex(
                name: "IX_MessageChats_UserId",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "AvatarColor",
                table: "MessageChats");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "MessageChats");

            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                table: "MessageChats",
                type: "character varying(256)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Message",
                table: "MessageChats",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10000)",
                oldMaxLength: 10000);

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

            migrationBuilder.AddForeignKey(
                name: "fx_user_chats",
                table: "MessageChats",
                column: "UserName",
                principalTable: "User",
                principalColumn: "UserName",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
