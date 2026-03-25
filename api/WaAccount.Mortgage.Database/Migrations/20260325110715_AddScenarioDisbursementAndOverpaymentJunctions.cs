using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddScenarioDisbursementAndOverpaymentJunctions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScenarioDisbursements",
                columns: table => new
                {
                    ScenarioId = table.Column<int>(type: "integer", nullable: false),
                    DisbursementId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScenarioDisbursements", x => new { x.ScenarioId, x.DisbursementId });
                    table.ForeignKey(
                        name: "FK_ScenarioDisbursements_Disbursement_DisbursementId",
                        column: x => x.DisbursementId,
                        principalTable: "Disbursement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScenarioDisbursements_Scenario_ScenarioId",
                        column: x => x.ScenarioId,
                        principalTable: "Scenario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScenarioOverpayments",
                columns: table => new
                {
                    ScenarioId = table.Column<int>(type: "integer", nullable: false),
                    OverpaymentId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScenarioOverpayments", x => new { x.ScenarioId, x.OverpaymentId });
                    table.ForeignKey(
                        name: "FK_ScenarioOverpayments_Overpayments_OverpaymentId",
                        column: x => x.OverpaymentId,
                        principalTable: "Overpayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScenarioOverpayments_Scenario_ScenarioId",
                        column: x => x.ScenarioId,
                        principalTable: "Scenario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScenarioDisbursements_DisbursementId",
                table: "ScenarioDisbursements",
                column: "DisbursementId");

            migrationBuilder.CreateIndex(
                name: "IX_ScenarioOverpayments_OverpaymentId",
                table: "ScenarioOverpayments",
                column: "OverpaymentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScenarioDisbursements");

            migrationBuilder.DropTable(
                name: "ScenarioOverpayments");
        }
    }
}
