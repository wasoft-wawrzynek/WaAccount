using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace WaAccount.Investments.Database.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(InvestmentsDbContext))]
    [Migration("20261104110000_AllowDepositDestinationAmount")]
    public partial class AllowDepositDestinationAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_InvestmentOperations_Consistency",
                schema: "investments",
                table: "InvestmentOperations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InvestmentOperations_Consistency",
                schema: "investments",
                table: "InvestmentOperations",
                sql: "(\"Type\" = 0 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND (\"DestinationAmount\" IS NULL OR \"DestinationAmount\" > 0)) OR (\"Type\" = 1 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" IN (2, 3) AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 4 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 5 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 6 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 7 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND (\"DestinationAmount\" IS NULL OR \"DestinationAmount\" > 0))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_InvestmentOperations_Consistency",
                schema: "investments",
                table: "InvestmentOperations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InvestmentOperations_Consistency",
                schema: "investments",
                table: "InvestmentOperations",
                sql: "(\"Type\" = 0 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 1 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" IN (2, 3) AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 4 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 5 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 6 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 7 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND (\"DestinationAmount\" IS NULL OR \"DestinationAmount\" > 0))");
        }
    }
}
