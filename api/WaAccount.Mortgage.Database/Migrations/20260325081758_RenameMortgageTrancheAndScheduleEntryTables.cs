using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class RenameMortgageTrancheAndScheduleEntryTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MortgageTranches_Mortgages_MortgageId",
                table: "MortgageTranches");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleEntries_ScheduleVersions_ScheduleVersionId",
                table: "ScheduleEntries");

            migrationBuilder.DropPrimaryKey(
                name: "PK_MortgageTranches",
                table: "MortgageTranches");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ScheduleEntries",
                table: "ScheduleEntries");

            migrationBuilder.RenameTable(
                name: "MortgageTranches",
                newName: "Disbursement");

            migrationBuilder.RenameTable(
                name: "ScheduleEntries",
                newName: "Installment");

            migrationBuilder.RenameIndex(
                name: "IX_MortgageTranches_MortgageId",
                table: "Disbursement",
                newName: "IX_Disbursement_MortgageId");

            migrationBuilder.RenameIndex(
                name: "IX_ScheduleEntries_ScheduleVersionId",
                table: "Installment",
                newName: "IX_Installment_ScheduleVersionId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Disbursement",
                table: "Disbursement",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Installment",
                table: "Installment",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Disbursement_Mortgages_MortgageId",
                table: "Disbursement",
                column: "MortgageId",
                principalTable: "Mortgages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Installment_ScheduleVersions_ScheduleVersionId",
                table: "Installment",
                column: "ScheduleVersionId",
                principalTable: "ScheduleVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Disbursement_Mortgages_MortgageId",
                table: "Disbursement");

            migrationBuilder.DropForeignKey(
                name: "FK_Installment_ScheduleVersions_ScheduleVersionId",
                table: "Installment");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Disbursement",
                table: "Disbursement");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Installment",
                table: "Installment");

            migrationBuilder.RenameTable(
                name: "Disbursement",
                newName: "MortgageTranches");

            migrationBuilder.RenameTable(
                name: "Installment",
                newName: "ScheduleEntries");

            migrationBuilder.RenameIndex(
                name: "IX_Disbursement_MortgageId",
                table: "MortgageTranches",
                newName: "IX_MortgageTranches_MortgageId");

            migrationBuilder.RenameIndex(
                name: "IX_Installment_ScheduleVersionId",
                table: "ScheduleEntries",
                newName: "IX_ScheduleEntries_ScheduleVersionId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_MortgageTranches",
                table: "MortgageTranches",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ScheduleEntries",
                table: "ScheduleEntries",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MortgageTranches_Mortgages_MortgageId",
                table: "MortgageTranches",
                column: "MortgageId",
                principalTable: "Mortgages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleEntries_ScheduleVersions_ScheduleVersionId",
                table: "ScheduleEntries",
                column: "ScheduleVersionId",
                principalTable: "ScheduleVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
