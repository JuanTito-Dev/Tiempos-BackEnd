using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LosTiempos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Mesageschats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                table: "User",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_User_UserName",
                table: "User",
                column: "UserName");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Streams_broadcastId",
                table: "Streams",
                column: "broadcastId");

            migrationBuilder.CreateTable(
                name: "MessageChats",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Message = table.Column<string>(type: "text", nullable: false),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "character varying(256)", nullable: false),
                    BroadCastIdYt = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageChats", x => x.id);
                    table.ForeignKey(
                        name: "fx_stream_chats",
                        column: x => x.BroadCastIdYt,
                        principalTable: "Streams",
                        principalColumn: "broadcastId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fx_user_chats",
                        column: x => x.UserName,
                        principalTable: "User",
                        principalColumn: "UserName",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MessageChats_BroadCastIdYt",
                table: "MessageChats",
                column: "BroadCastIdYt");

            migrationBuilder.CreateIndex(
                name: "IX_MessageChats_UserName",
                table: "MessageChats",
                column: "UserName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MessageChats");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_User_UserName",
                table: "User");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Streams_broadcastId",
                table: "Streams");

            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                table: "User",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256);
        }
    }
}
