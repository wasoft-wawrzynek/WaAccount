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
                name: "Loans",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Loans_Users_UserId",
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
                    LoanId = table.Column<int>(type: "integer", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InterestYear = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvestmentOperations", x => x.Id);
                    table.CheckConstraint("CK_InvestmentOperations_Amount_Positive", "\"Amount\" > 0");
                    table.CheckConstraint("CK_InvestmentOperations_Consistency", "(\"Type\" IN (0, 1) AND \"LoanId\" IS NULL AND \"InterestYear\" IS NULL) OR (\"Type\" IN (2, 3) AND \"LoanId\" IS NOT NULL AND \"InterestYear\" IS NULL) OR (\"Type\" = 4 AND \"LoanId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_InvestmentOperations_Loans_LoanId",
                        column: x => x.LoanId,
                        principalSchema: "investments",
                        principalTable: "Loans",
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
                name: "IX_InvestmentOperations_Loan_InterestYear_Type",
                schema: "investments",
                table: "InvestmentOperations",
                columns: new[] { "LoanId", "InterestYear", "Type" },
                unique: true,
                filter: "\"Type\" = 4 AND \"LoanId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentOperations_LoanId",
                schema: "investments",
                table: "InvestmentOperations",
                column: "LoanId");

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentOperations_User_Date_Id",
                schema: "investments",
                table: "InvestmentOperations",
                columns: new[] { "UserId", "Date", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Loans_UserId",
                schema: "investments",
                table: "Loans",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvestmentOperations",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Loans",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "investments");
        }
    }
}
