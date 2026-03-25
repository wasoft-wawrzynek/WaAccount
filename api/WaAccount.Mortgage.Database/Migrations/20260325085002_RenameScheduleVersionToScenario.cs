using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class RenameScheduleVersionToScenario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Installment_ScheduleVersions_ScheduleVersionId",
                table: "Installment");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleVersions_MortgageId",
                table: "ScheduleVersions");

            migrationBuilder.RenameTable(
                name: "ScheduleVersions",
                newName: "Scenario");

            migrationBuilder.RenameIndex(
                name: "IX_Installment_ScheduleVersionId",
                table: "Installment",
                newName: "IX_Installment_ScenarioId");

            migrationBuilder.RenameColumn(
                name: "ScheduleVersionId",
                table: "Installment",
                newName: "ScenarioId");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Scenario",
                type: "text",
                nullable: false,
                defaultValue: "Main");

            migrationBuilder.AddColumn<bool>(
                name: "IsMain",
                table: "Scenario",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_Scenario_MortgageId",
                table: "Scenario",
                column: "MortgageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Installment_Scenario_ScenarioId",
                table: "Installment",
                column: "ScenarioId",
                principalTable: "Scenario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Installment_Scenario_ScenarioId",
                table: "Installment");

            migrationBuilder.DropIndex(
                name: "IX_Scenario_MortgageId",
                table: "Scenario");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Scenario");

            migrationBuilder.DropColumn(
                name: "IsMain",
                table: "Scenario");

            migrationBuilder.RenameTable(
                name: "Scenario",
                newName: "ScheduleVersions");

            migrationBuilder.RenameIndex(
                name: "IX_Installment_ScenarioId",
                table: "Installment",
                newName: "IX_Installment_ScheduleVersionId");

            migrationBuilder.RenameColumn(
                name: "ScenarioId",
                table: "Installment",
                newName: "ScheduleVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_MortgageId",
                table: "ScheduleVersions",
                column: "MortgageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Installment_ScheduleVersions_ScheduleVersionId",
                table: "Installment",
                column: "ScheduleVersionId",
                principalTable: "ScheduleVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
