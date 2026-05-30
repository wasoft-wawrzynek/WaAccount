using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class SharingMortgageWithMultipleUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Mortgages_Users_UserId",
                table: "Mortgages");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "Mortgages",
                newName: "OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Mortgages_UserId",
                table: "Mortgages",
                newName: "IX_Mortgages_OwnerId");

            migrationBuilder.CreateTable(
                name: "MortgageUsers",
                columns: table => new
                {
                    MortgageId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MortgageUsers", x => new { x.MortgageId, x.UserId });
                    table.ForeignKey(
                        name: "FK_MortgageUsers_Mortgages_MortgageId",
                        column: x => x.MortgageId,
                        principalTable: "Mortgages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MortgageUsers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MortgageUsers_UserId",
                table: "MortgageUsers",
                column: "UserId");

            migrationBuilder.Sql(
                "INSERT INTO \"MortgageUsers\" (\"MortgageId\", \"UserId\") " +
                "SELECT \"Id\", \"OwnerId\" FROM \"Mortgages\" WHERE \"OwnerId\" IS NOT NULL;");
            migrationBuilder.AddForeignKey(
                name: "FK_Mortgages_Users_OwnerId",
                table: "Mortgages",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Mortgages_Users_OwnerId",
                table: "Mortgages");

            migrationBuilder.DropTable(
                name: "MortgageUsers");

            migrationBuilder.RenameColumn(
                name: "OwnerId",
                table: "Mortgages",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Mortgages_OwnerId",
                table: "Mortgages",
                newName: "IX_Mortgages_UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Mortgages_Users_UserId",
                table: "Mortgages",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
