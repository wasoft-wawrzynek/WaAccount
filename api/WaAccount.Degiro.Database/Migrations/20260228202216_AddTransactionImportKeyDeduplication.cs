using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Degiro.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionImportKeyDeduplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId",
                table: "Transactions");

            migrationBuilder.AddColumn<string>(
                name: "ImportKey",
                table: "Transactions",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_ImportKey",
                table: "Transactions",
                columns: new[] { "UserId", "ImportKey" },
                unique: true,
                filter: "\"ImportKey\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId_ImportKey",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ImportKey",
                table: "Transactions");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId",
                table: "Transactions",
                column: "UserId");
        }
    }
}
