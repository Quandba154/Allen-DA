using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Allen.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updaterelationbetweendeckcloneuser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserCloneDecks_Decks_DeckEntityId",
                table: "UserCloneDecks");

            migrationBuilder.DropForeignKey(
                name: "FK_UserCloneDecks_Decks_DeckId",
                table: "UserCloneDecks");

            migrationBuilder.DropIndex(
                name: "IX_UserCloneDecks_DeckEntityId",
                table: "UserCloneDecks");

            migrationBuilder.DropColumn(
                name: "DeckEntityId",
                table: "UserCloneDecks");

            migrationBuilder.AddForeignKey(
                name: "FK_UserCloneDecks_Decks_DeckId",
                table: "UserCloneDecks",
                column: "DeckId",
                principalTable: "Decks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserCloneDecks_Decks_DeckId",
                table: "UserCloneDecks");

            migrationBuilder.AddColumn<Guid>(
                name: "DeckEntityId",
                table: "UserCloneDecks",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserCloneDecks_DeckEntityId",
                table: "UserCloneDecks",
                column: "DeckEntityId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserCloneDecks_Decks_DeckEntityId",
                table: "UserCloneDecks",
                column: "DeckEntityId",
                principalTable: "Decks",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserCloneDecks_Decks_DeckId",
                table: "UserCloneDecks",
                column: "DeckId",
                principalTable: "Decks",
                principalColumn: "Id");
        }
    }
}
