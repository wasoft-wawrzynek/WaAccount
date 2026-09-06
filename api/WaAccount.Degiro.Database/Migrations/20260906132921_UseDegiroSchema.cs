using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Degiro.Database.Migrations
{
    /// <inheritdoc />
    public partial class UseDegiroSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "degiro");

            migrationBuilder.Sql(
                @"DO $$
BEGIN
    IF to_regclass('public.""Users""') IS NOT NULL THEN
        ALTER TABLE public.""Users"" SET SCHEMA degiro;
    END IF;

    IF to_regclass('public.""Transactions""') IS NOT NULL THEN
        ALTER TABLE public.""Transactions"" SET SCHEMA degiro;
    END IF;

    IF to_regclass('public.""PurchaseLots""') IS NOT NULL THEN
        ALTER TABLE public.""PurchaseLots"" SET SCHEMA degiro;
    END IF;

    IF to_regclass('public.""Positions""') IS NOT NULL THEN
        ALTER TABLE public.""Positions"" SET SCHEMA degiro;
    END IF;

    IF to_regclass('public.""LotAllocations""') IS NOT NULL THEN
        ALTER TABLE public.""LotAllocations"" SET SCHEMA degiro;
    END IF;

    IF to_regclass('public.""FinancialProducts""') IS NOT NULL THEN
        ALTER TABLE public.""FinancialProducts"" SET SCHEMA degiro;
    END IF;

    IF to_regclass('public.""ExchangeRates""') IS NOT NULL THEN
        ALTER TABLE public.""ExchangeRates"" SET SCHEMA degiro;
    END IF;
END $$;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Users",
                schema: "degiro",
                newName: "Users",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Transactions",
                schema: "degiro",
                newName: "Transactions",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "PurchaseLots",
                schema: "degiro",
                newName: "PurchaseLots",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "Positions",
                schema: "degiro",
                newName: "Positions",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "LotAllocations",
                schema: "degiro",
                newName: "LotAllocations",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "FinancialProducts",
                schema: "degiro",
                newName: "FinancialProducts",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "ExchangeRates",
                schema: "degiro",
                newName: "ExchangeRates",
                newSchema: "public");
        }
    }
}
