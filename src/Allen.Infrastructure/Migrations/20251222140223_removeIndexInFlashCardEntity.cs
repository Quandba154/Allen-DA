using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Allen.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class removeIndexInFlashCardEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserCloneDecks_UserId_DeckId",
                table: "UserCloneDecks");

            migrationBuilder.DropIndex(
                name: "IX_FlashCards_DeckId_CreatedAt",
                table: "FlashCards");

            migrationBuilder.DropIndex(
                name: "IX_FlashCards_DeckId_RelationVocabularyCardId",
                table: "FlashCards");

            migrationBuilder.DropIndex(
                name: "IX_CardStates_Repetition_NextReviewDate",
                table: "CardStates");

            migrationBuilder.CreateIndex(
                name: "IX_UserCloneDecks_UserId",
                table: "UserCloneDecks",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FlashCards_DeckId",
                table: "FlashCards",
                column: "DeckId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserCloneDecks_UserId",
                table: "UserCloneDecks");

            migrationBuilder.DropIndex(
                name: "IX_FlashCards_DeckId",
                table: "FlashCards");

            migrationBuilder.CreateIndex(
                name: "IX_UserCloneDecks_UserId_DeckId",
                table: "UserCloneDecks",
                columns: new[] { "UserId", "DeckId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FlashCards_DeckId_CreatedAt",
                table: "FlashCards",
                columns: new[] { "DeckId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FlashCards_DeckId_RelationVocabularyCardId",
                table: "FlashCards",
                columns: new[] { "DeckId", "RelationVocabularyCardId" },
                unique: true,
                filter: "[RelationVocabularyCardId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CardStates_Repetition_NextReviewDate",
                table: "CardStates",
                columns: new[] { "Repetition", "NextReviewDate" });
        }
    }
}
