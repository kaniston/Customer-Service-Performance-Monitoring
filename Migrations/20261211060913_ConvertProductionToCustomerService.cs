using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HyundaiPerformanceMonitoring.Migrations
{
    /// <inheritdoc />
    public partial class ConvertProductionToCustomerService : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DowntimeMinutes",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "IdealCycleTimeSeconds",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "MachineName",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "PlannedProductionMinutes",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "Shift",
                table: "ProductionRecords");

            migrationBuilder.RenameColumn(
                name: "TotalCount",
                table: "ProductionRecords",
                newName: "TotalRequests");

            migrationBuilder.RenameColumn(
                name: "ProductionDate",
                table: "ProductionRecords",
                newName: "ServiceDate");

            migrationBuilder.RenameColumn(
                name: "GoodCount",
                table: "ProductionRecords",
                newName: "TargetRequests");

            migrationBuilder.AddColumn<int>(
                name: "CompletedRequests",
                table: "ProductionRecords",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "CustomerSatisfaction",
                table: "ProductionRecords",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DowntimeHours",
                table: "ProductionRecords",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "EmployeeUserId",
                table: "ProductionRecords",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "ProductiveHours",
                table: "ProductionRecords",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ReworkCount",
                table: "ProductionRecords",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "WorkingHours",
                table: "ProductionRecords",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRecords_EmployeeUserId",
                table: "ProductionRecords",
                column: "EmployeeUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionRecords_AspNetUsers_EmployeeUserId",
                table: "ProductionRecords",
                column: "EmployeeUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionRecords_AspNetUsers_EmployeeUserId",
                table: "ProductionRecords");

            migrationBuilder.DropIndex(
                name: "IX_ProductionRecords_EmployeeUserId",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "CompletedRequests",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "CustomerSatisfaction",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "DowntimeHours",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "EmployeeUserId",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "ProductiveHours",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "ReworkCount",
                table: "ProductionRecords");

            migrationBuilder.DropColumn(
                name: "WorkingHours",
                table: "ProductionRecords");

            migrationBuilder.RenameColumn(
                name: "TotalRequests",
                table: "ProductionRecords",
                newName: "TotalCount");

            migrationBuilder.RenameColumn(
                name: "TargetRequests",
                table: "ProductionRecords",
                newName: "GoodCount");

            migrationBuilder.RenameColumn(
                name: "ServiceDate",
                table: "ProductionRecords",
                newName: "ProductionDate");

            migrationBuilder.AddColumn<decimal>(
                name: "DowntimeMinutes",
                table: "ProductionRecords",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IdealCycleTimeSeconds",
                table: "ProductionRecords",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "MachineName",
                table: "ProductionRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "PlannedProductionMinutes",
                table: "ProductionRecords",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Shift",
                table: "ProductionRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }
    }
}
