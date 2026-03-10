using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class UserDrivenInstallments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TriggerTrancheDisbursementId",
                table: "ScheduleVersions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TargetInstallmentAmount",
                table: "Overpayments",
                type: "numeric",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DisbursementDate",
                table: "MortgageTranches",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<DateTime>(
                name: "LoanStartDate",
                table: "Mortgages",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_TriggerTrancheDisbursementId",
                table: "ScheduleVersions",
                column: "TriggerTrancheDisbursementId");

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleVersions_MortgageTranches_TriggerTrancheDisbursemen~",
                table: "ScheduleVersions",
                column: "TriggerTrancheDisbursementId",
                principalTable: "MortgageTranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleVersions_MortgageTranches_TriggerTrancheDisbursemen~",
                table: "ScheduleVersions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleVersions_TriggerTrancheDisbursementId",
                table: "ScheduleVersions");

            migrationBuilder.DropColumn(
                name: "TriggerTrancheDisbursementId",
                table: "ScheduleVersions");

            migrationBuilder.DropColumn(
                name: "TargetInstallmentAmount",
                table: "Overpayments");

            migrationBuilder.DropColumn(
                name: "LoanStartDate",
                table: "Mortgages");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DisbursementDate",
                table: "MortgageTranches",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }
    }
}
