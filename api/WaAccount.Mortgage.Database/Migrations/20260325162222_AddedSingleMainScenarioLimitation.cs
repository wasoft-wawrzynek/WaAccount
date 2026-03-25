using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddedSingleMainScenarioLimitation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Scenario_MortgageId",
                table: "Scenario");

            migrationBuilder.CreateIndex(
                name: "IX_Scenario_MainPerMortgage",
                table: "Scenario",
                columns: new[] { "MortgageId", "IsMain" },
                unique: true,
                filter: "\"IsMain\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Scenario_MainPerMortgage",
                table: "Scenario");

            migrationBuilder.CreateIndex(
                name: "IX_Scenario_MortgageId",
                table: "Scenario",
                column: "MortgageId");
        }
    }
}
