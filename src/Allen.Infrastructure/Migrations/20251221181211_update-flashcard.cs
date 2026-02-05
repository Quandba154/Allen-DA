using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Allen.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updateflashcard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Word",
                table: "Vocabularies",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_Word",
                table: "Vocabularies",
                column: "Word",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FlashCards_DeckId_RelationVocabularyCardId",
                table: "FlashCards",
                columns: new[] { "DeckId", "RelationVocabularyCardId" },
                unique: true,
                filter: "[RelationVocabularyCardId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_FlashCards_Vocabularies_RelationVocabularyCardId",
                table: "FlashCards",
                column: "RelationVocabularyCardId",
                principalTable: "Vocabularies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FlashCards_Vocabularies_RelationVocabularyCardId",
                table: "FlashCards");

            migrationBuilder.DropIndex(
                name: "IX_Vocabularies_Word",
                table: "Vocabularies");

            migrationBuilder.DropIndex(
                name: "IX_FlashCards_DeckId_RelationVocabularyCardId",
                table: "FlashCards");

            migrationBuilder.AlterColumn<string>(
                name: "Word",
                table: "Vocabularies",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
