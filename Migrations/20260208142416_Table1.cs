using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_project.Migrations
{
    /// <inheritdoc />
    public partial class Table1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RechargePlanId",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_RechargePlanId",
                table: "Transactions",
                column: "RechargePlanId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_RechargePlans_RechargePlanId",
                table: "Transactions",
                column: "RechargePlanId",
                principalTable: "RechargePlans",
                principalColumn: "PlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_RechargePlans_RechargePlanId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_RechargePlanId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RechargePlanId",
                table: "Transactions");
        }
    }
}
