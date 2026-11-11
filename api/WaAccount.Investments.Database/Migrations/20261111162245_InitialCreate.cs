using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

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
                name: "Currencies",
                schema: "investments",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Currencies", x => x.Code);
                });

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
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AccountType = table.Column<int>(type: "integer", nullable: false),
                    Liquidity = table.Column<int>(type: "integer", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    table.CheckConstraint("CK_Accounts_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
                    table.ForeignKey(
                        name: "FK_Accounts_Currencies_CurrencyCode",
                        column: x => x.CurrencyCode,
                        principalSchema: "investments",
                        principalTable: "Currencies",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Accounts_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "investments",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Operations",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Operations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Operations_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "investments",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Loans",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    AccountId = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loans", x => x.Id);
                    table.CheckConstraint("CK_Loans_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
                    table.ForeignKey(
                        name: "FK_Loans_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "investments",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Loans_Currencies_CurrencyCode",
                        column: x => x.CurrencyCode,
                        principalSchema: "investments",
                        principalTable: "Currencies",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExternalOperationEntries",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OperationId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalOperationEntries", x => x.Id);
                    table.CheckConstraint("CK_ExternalOperationEntries_Amount_NotZero", "\"Amount\" <> 0");
                    table.CheckConstraint("CK_ExternalOperationEntries_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
                    table.ForeignKey(
                        name: "FK_ExternalOperationEntries_Currencies_CurrencyCode",
                        column: x => x.CurrencyCode,
                        principalSchema: "investments",
                        principalTable: "Currencies",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExternalOperationEntries_Operations_OperationId",
                        column: x => x.OperationId,
                        principalSchema: "investments",
                        principalTable: "Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InternalOperationEntries",
                schema: "investments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OperationId = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InternalOperationEntries", x => x.Id);
                    table.CheckConstraint("CK_InternalOperationEntries_Amount_NotZero", "\"Amount\" <> 0");
                    table.ForeignKey(
                        name: "FK_InternalOperationEntries_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "investments",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InternalOperationEntries_Operations_OperationId",
                        column: x => x.OperationId,
                        principalSchema: "investments",
                        principalTable: "Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "investments",
                table: "Currencies",
                columns: new[] { "Code", "Name" },
                values: new object[,]
                {
                    { "CHF", "Swiss Franc" },
                    { "CZK", "Czech Koruna" },
                    { "DKK", "Danish Krone" },
                    { "EUR", "Euro" },
                    { "GBP", "Pound Sterling" },
                    { "JPY", "Japanese Yen" },
                    { "NOK", "Norwegian Krone" },
                    { "PLN", "Polish Zloty" },
                    { "SEK", "Swedish Krona" },
                    { "USD", "US Dollar" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_CurrencyCode",
                schema: "investments",
                table: "Accounts",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId_IsActive",
                schema: "investments",
                table: "Accounts",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ExternalOperationEntries_CurrencyCode",
                schema: "investments",
                table: "ExternalOperationEntries",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalOperationEntries_OperationId",
                schema: "investments",
                table: "ExternalOperationEntries",
                column: "OperationId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalOperationEntries_AccountId",
                schema: "investments",
                table: "InternalOperationEntries",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalOperationEntries_OperationId",
                schema: "investments",
                table: "InternalOperationEntries",
                column: "OperationId");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_AccountId",
                schema: "investments",
                table: "Loans",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Loans_CurrencyCode",
                schema: "investments",
                table: "Loans",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_Operations_User_Date_Id",
                schema: "investments",
                table: "Operations",
                columns: new[] { "UserId", "Date", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExternalOperationEntries",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "InternalOperationEntries",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Loans",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Operations",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Currencies",
                schema: "investments");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "investments");
        }
    }
}
