using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WaAccount.Mortgage.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersTableForMortgage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    IdentityProvider = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.Sql(@"
                INSERT INTO ""Users"" (""Id"", ""Email"", ""IdentityProvider"")
                SELECT DISTINCT m.""UserId"", '', ''
                FROM ""Mortgages"" m
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM ""Users"" u
                    WHERE u.""Id"" = m.""UserId""
                );
            ");

            migrationBuilder.AddForeignKey(
                name: "FK_Mortgages_Users_UserId",
                table: "Mortgages",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Mortgages_Users_UserId",
                table: "Mortgages");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
