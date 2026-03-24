using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddMortgageScenarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MortgageScenarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MortgageScenarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MortgageScenarios_Mortgages_MortgageId",
                        column: x => x.MortgageId,
                        principalTable: "Mortgages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MortgageScenarioDisbursements",
                columns: table => new
                {
                    ScenarioId = table.Column<int>(type: "integer", nullable: false),
                    TrancheId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MortgageScenarioDisbursements", x => new { x.ScenarioId, x.TrancheId });
                    table.ForeignKey(
                        name: "FK_MortgageScenarioDisbursements_MortgageScenarios_ScenarioId",
                        column: x => x.ScenarioId,
                        principalTable: "MortgageScenarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MortgageScenarioDisbursements_MortgageTranches_TrancheId",
                        column: x => x.TrancheId,
                        principalTable: "MortgageTranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MortgageScenarioOverpayments",
                columns: table => new
                {
                    ScenarioId = table.Column<int>(type: "integer", nullable: false),
                    OverpaymentId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MortgageScenarioOverpayments", x => new { x.ScenarioId, x.OverpaymentId });
                    table.ForeignKey(
                        name: "FK_MortgageScenarioOverpayments_MortgageScenarios_ScenarioId",
                        column: x => x.ScenarioId,
                        principalTable: "MortgageScenarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MortgageScenarioOverpayments_Overpayments_OverpaymentId",
                        column: x => x.OverpaymentId,
                        principalTable: "Overpayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MortgageScenarioDisbursements_TrancheId",
                table: "MortgageScenarioDisbursements",
                column: "TrancheId");

            migrationBuilder.CreateIndex(
                name: "IX_MortgageScenarioOverpayments_OverpaymentId",
                table: "MortgageScenarioOverpayments",
                column: "OverpaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_MortgageScenarios_MortgageId",
                table: "MortgageScenarios",
                column: "MortgageId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MortgageScenarioDisbursements");

            migrationBuilder.DropTable(
                name: "MortgageScenarioOverpayments");

            migrationBuilder.DropTable(
                name: "MortgageScenarios");
        }
    }
}
