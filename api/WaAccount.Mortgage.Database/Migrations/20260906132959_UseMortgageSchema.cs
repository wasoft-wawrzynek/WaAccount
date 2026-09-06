using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class UseMortgageSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "mortgage");

            migrationBuilder.Sql(
                @"DO $$
BEGIN
    IF to_regclass('public.""Users""') IS NOT NULL THEN
        ALTER TABLE public.""Users"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""Scenarios""') IS NOT NULL THEN
        ALTER TABLE public.""Scenarios"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""ScenarioOverpayments""') IS NOT NULL THEN
        ALTER TABLE public.""ScenarioOverpayments"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""ScenarioDisbursements""') IS NOT NULL THEN
        ALTER TABLE public.""ScenarioDisbursements"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""Overpayments""') IS NOT NULL THEN
        ALTER TABLE public.""Overpayments"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""MortgageUsers""') IS NOT NULL THEN
        ALTER TABLE public.""MortgageUsers"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""Mortgages""') IS NOT NULL THEN
        ALTER TABLE public.""Mortgages"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""InterestRateChanges""') IS NOT NULL THEN
        ALTER TABLE public.""InterestRateChanges"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""Installments""') IS NOT NULL THEN
        ALTER TABLE public.""Installments"" SET SCHEMA mortgage;
    END IF;

    IF to_regclass('public.""Disbursements""') IS NOT NULL THEN
        ALTER TABLE public.""Disbursements"" SET SCHEMA mortgage;
    END IF;
END $$;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Users",
                schema: "mortgage",
                newName: "Users",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Scenarios",
                schema: "mortgage",
                newName: "Scenarios",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "ScenarioOverpayments",
                schema: "mortgage",
                newName: "ScenarioOverpayments",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "ScenarioDisbursements",
                schema: "mortgage",
                newName: "ScenarioDisbursements",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Overpayments",
                schema: "mortgage",
                newName: "Overpayments",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "MortgageUsers",
                schema: "mortgage",
                newName: "MortgageUsers",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Mortgages",
                schema: "mortgage",
                newName: "Mortgages",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "InterestRateChanges",
                schema: "mortgage",
                newName: "InterestRateChanges",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Installments",
                schema: "mortgage",
                newName: "Installments",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Disbursements",
                schema: "mortgage",
                newName: "Disbursements",
                newSchema: "public");
        }
    }
}
