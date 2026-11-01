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
            migrationBuilder.EnsureSchema(
                name: "investments");

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    IdentityProvider = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Accounts",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Liquidity = table.Column<int>(type: "integer", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    table.CheckConstraint("CK_Accounts_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
                    table.ForeignKey(
                        name: "FK_Accounts_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "investments",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvestmentOperations",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    SourceAccountId = table.Column<int>(type: "integer", nullable: true),
                    DestinationAccountId = table.Column<int>(type: "integer", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    DestinationAmount = table.Column<decimal>(type: "numeric", nullable: true),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InterestYear = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvestmentOperations", x => x.Id);
                    table.CheckConstraint("CK_InvestmentOperations_Amount_Positive", "((\"Type\" = 6 AND \"Amount\" <> 0) OR (\"Type\" <> 6 AND \"Amount\" > 0))");
                    table.CheckConstraint("CK_InvestmentOperations_Consistency", "(\"Type\" = 0 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 1 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" IN (2, 3) AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 4 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 5 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 6 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR (\"Type\" = 7 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND (\"DestinationAmount\" IS NULL OR \"DestinationAmount\" > 0))");
                    table.ForeignKey(
                        name: "FK_InvestmentOperations_Accounts_DestinationAccountId",
                        column: x => x.DestinationAccountId,
                        principalSchema: "investments",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvestmentOperations_Accounts_SourceAccountId",
                        column: x => x.SourceAccountId,
                        principalSchema: "investments",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvestmentOperations_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "investments",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId_IsArchived",
                schema: "investments",
                table: "Accounts",
                columns: new[] { "UserId", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentOperations_DestinationAccountId",
                schema: "investments",
                table: "InvestmentOperations",
                column: "DestinationAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentOperations_User_Date_Id",
                schema: "investments",
                table: "InvestmentOperations",
                columns: new[] { "UserId", "Date", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentOperations_SourceAccountId",
                schema: "investments",
                table: "InvestmentOperations",
                column: "SourceAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentOperations_LoanInterest_Year",
                schema: "investments",
                table: "InvestmentOperations",
                columns: new[] { "DestinationAccountId", "InterestYear", "Type" },
                unique: true,
                filter: "\"Type\" = 4 AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvestmentOperations",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "investments");
        }
    }
}
