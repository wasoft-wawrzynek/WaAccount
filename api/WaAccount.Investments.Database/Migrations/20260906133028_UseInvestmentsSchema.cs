using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Investments.Database.Migrations
{
    /// <inheritdoc />
    public partial class UseInvestmentsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "investments");

            migrationBuilder.Sql(
                @"DO $$
BEGIN
    IF to_regclass('public.""SelfLoanTransactions""') IS NOT NULL THEN
        ALTER TABLE public.""SelfLoanTransactions"" SET SCHEMA investments;
    END IF;

    IF to_regclass('public.""SelfLoans""') IS NOT NULL THEN
        ALTER TABLE public.""SelfLoans"" SET SCHEMA investments;
    END IF;

    IF to_regclass('public.""RetirementTransactions""') IS NOT NULL THEN
        ALTER TABLE public.""RetirementTransactions"" SET SCHEMA investments;
    END IF;

    IF to_regclass('public.""RetirementAccounts""') IS NOT NULL THEN
        ALTER TABLE public.""RetirementAccounts"" SET SCHEMA investments;
    END IF;
END $$;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "SelfLoanTransactions",
                schema: "investments",
                newName: "SelfLoanTransactions",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "SelfLoans",
                schema: "investments",
                newName: "SelfLoans",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "RetirementTransactions",
                schema: "investments",
                newName: "RetirementTransactions",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "RetirementAccounts",
                schema: "investments",
                newName: "RetirementAccounts",
                newSchema: "public");
        }
    }
}
