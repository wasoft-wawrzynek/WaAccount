using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Mortgages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    TotalInstallments = table.Column<int>(type: "integer", nullable: false),
                    GracePeriodMonths = table.Column<int>(type: "integer", nullable: false),
                    WiborFrequency = table.Column<int>(type: "integer", nullable: false),
                    BankMargin = table.Column<decimal>(type: "numeric", nullable: false),
                    InstallmentDay = table.Column<int>(type: "integer", nullable: false),
                    LoanStartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mortgages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InterestRateChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    NewWiborRate = table.Column<decimal>(type: "numeric", nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterestRateChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterestRateChanges_Mortgages_MortgageId",
                        column: x => x.MortgageId,
                        principalTable: "Mortgages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MortgageTranches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    DisbursementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MortgageTranches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MortgageTranches_Mortgages_MortgageId",
                        column: x => x.MortgageId,
                        principalTable: "Mortgages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Overpayments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccruedInterest = table.Column<decimal>(type: "numeric", nullable: false),
                    PrincipalReduction = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Overpayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Overpayments_Mortgages_MortgageId",
                        column: x => x.MortgageId,
                        principalTable: "Mortgages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScheduleVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    Trigger = table.Column<int>(type: "integer", nullable: false),
                    TriggerInterestRateChangeId = table.Column<int>(type: "integer", nullable: true),
                    TriggerOverpaymentId = table.Column<int>(type: "integer", nullable: true),
                    TriggerTrancheDisbursementId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleVersions_InterestRateChanges_TriggerInterestRateCha~",
                        column: x => x.TriggerInterestRateChangeId,
                        principalTable: "InterestRateChanges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ScheduleVersions_MortgageTranches_TriggerTrancheDisbursemen~",
                        column: x => x.TriggerTrancheDisbursementId,
                        principalTable: "MortgageTranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ScheduleVersions_Mortgages_MortgageId",
                        column: x => x.MortgageId,
                        principalTable: "Mortgages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScheduleVersions_Overpayments_TriggerOverpaymentId",
                        column: x => x.TriggerOverpaymentId,
                        principalTable: "Overpayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ScheduleEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ScheduleVersionId = table.Column<int>(type: "integer", nullable: false),
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    InstallmentNumber = table.Column<int>(type: "integer", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OutstandingPrincipal = table.Column<decimal>(type: "numeric", nullable: false),
                    InstallmentAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    InterestAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    PrincipalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    DaysInPeriod = table.Column<int>(type: "integer", nullable: false),
                    WiborRate = table.Column<decimal>(type: "numeric", nullable: false),
                    BankMargin = table.Column<decimal>(type: "numeric", nullable: false),
                    IsGracePeriod = table.Column<bool>(type: "boolean", nullable: false),
                    TrancheAmount = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleEntries_ScheduleVersions_ScheduleVersionId",
                        column: x => x.ScheduleVersionId,
                        principalTable: "ScheduleVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InterestRateChanges_MortgageId",
                table: "InterestRateChanges",
                column: "MortgageId");

            migrationBuilder.CreateIndex(
                name: "IX_Mortgages_UserId",
                table: "Mortgages",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MortgageTranches_MortgageId",
                table: "MortgageTranches",
                column: "MortgageId");

            migrationBuilder.CreateIndex(
                name: "IX_Overpayments_MortgageId",
                table: "Overpayments",
                column: "MortgageId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleEntries_ScheduleVersionId",
                table: "ScheduleEntries",
                column: "ScheduleVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_MortgageId",
                table: "ScheduleVersions",
                column: "MortgageId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_TriggerInterestRateChangeId",
                table: "ScheduleVersions",
                column: "TriggerInterestRateChangeId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_TriggerOverpaymentId",
                table: "ScheduleVersions",
                column: "TriggerOverpaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_TriggerTrancheDisbursementId",
                table: "ScheduleVersions",
                column: "TriggerTrancheDisbursementId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScheduleEntries");

            migrationBuilder.DropTable(
                name: "ScheduleVersions");

            migrationBuilder.DropTable(
                name: "InterestRateChanges");

            migrationBuilder.DropTable(
                name: "MortgageTranches");

            migrationBuilder.DropTable(
                name: "Overpayments");

            migrationBuilder.DropTable(
                name: "Mortgages");
        }
    }
}
