using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Investments.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSelfLoanIdToTransaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SelfLoanId",
                schema: "investments",
                table: "RetirementTransactions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RetirementTransactions_SelfLoanId",
                schema: "investments",
                table: "RetirementTransactions",
                column: "SelfLoanId");

            migrationBuilder.AddForeignKey(
                name: "FK_RetirementTransactions_SelfLoans_SelfLoanId",
                schema: "investments",
                table: "RetirementTransactions",
                column: "SelfLoanId",
                principalSchema: "investments",
                principalTable: "SelfLoans",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RetirementTransactions_SelfLoans_SelfLoanId",
                schema: "investments",
                table: "RetirementTransactions");

            migrationBuilder.DropIndex(
                name: "IX_RetirementTransactions_SelfLoanId",
                schema: "investments",
                table: "RetirementTransactions");

            migrationBuilder.DropColumn(
                name: "SelfLoanId",
                schema: "investments",
                table: "RetirementTransactions");
        }
    }
}
