using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WaAccount.Investments.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RetirementAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    AccountType = table.Column<string>(type: "text", nullable: false),
                    LiquidityType = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetirementAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SelfLoans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    InterestRatePercent = table.Column<decimal>(type: "numeric", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SelfLoans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RetirementTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TransactionType = table.Column<string>(type: "text", nullable: false),
                    AccountId = table.Column<int>(type: "integer", nullable: true),
                    TargetAccountId = table.Column<int>(type: "integer", nullable: true),
                    AmountPln = table.Column<decimal>(type: "numeric", nullable: false),
                    AmountForeign = table.Column<decimal>(type: "numeric", nullable: true),
                    Note = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetirementTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetirementTransactions_RetirementAccounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "RetirementAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RetirementTransactions_RetirementAccounts_TargetAccountId",
                        column: x => x.TargetAccountId,
                        principalTable: "RetirementAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SelfLoanTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SelfLoanId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SelfLoanTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SelfLoanTransactions_SelfLoans_SelfLoanId",
                        column: x => x.SelfLoanId,
                        principalTable: "SelfLoans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetirementAccounts_UserId",
                table: "RetirementAccounts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RetirementTransactions_AccountId",
                table: "RetirementTransactions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RetirementTransactions_TargetAccountId",
                table: "RetirementTransactions",
                column: "TargetAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RetirementTransactions_UserId",
                table: "RetirementTransactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SelfLoans_UserId",
                table: "SelfLoans",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SelfLoanTransactions_SelfLoanId",
                table: "SelfLoanTransactions",
                column: "SelfLoanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetirementTransactions");

            migrationBuilder.DropTable(
                name: "SelfLoanTransactions");

            migrationBuilder.DropTable(
                name: "RetirementAccounts");

            migrationBuilder.DropTable(
                name: "SelfLoans");
        }
    }
}
