using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTargetInstallmentAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetInstallmentAmount",
                table: "Overpayments");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TargetInstallmentAmount",
                table: "Overpayments",
                type: "numeric",
                nullable: true);
        }
    }
}
