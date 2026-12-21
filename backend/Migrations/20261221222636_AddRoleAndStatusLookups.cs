using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddRoleAndStatusLookups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "users_role_check",
                schema: "public",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "risk_tasks_status_check",
                schema: "public",
                table: "risk_tasks");

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "public",
                columns: table => new
                {
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("roles_pkey", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "statuses",
                schema: "public",
                columns: table => new
                {
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("statuses_pkey", x => x.code);
                });

            migrationBuilder.InsertData(
                schema: "public",
                table: "roles",
                columns: new[] { "code", "name" },
                values: new object[,]
                {
                    { "Analyst", "Аналитик ИБ" },
                    { "Coordinator", "Координатор" },
                    { "SysAdmin", "Системный администратор" }
                });

            migrationBuilder.InsertData(
                schema: "public",
                table: "statuses",
                columns: new[] { "code", "name" },
                values: new object[,]
                {
                    { "Cancelled", "Отменена" },
                    { "Closed", "Риск устранён" },
                    { "InProgress", "В работе" },
                    { "New", "Зарегистрирована" }
                });

            migrationBuilder.AddForeignKey(
                name: "risk_tasks_status_fkey",
                schema: "public",
                table: "risk_tasks",
                column: "status",
                principalSchema: "public",
                principalTable: "statuses",
                principalColumn: "code");

            migrationBuilder.AddForeignKey(
                name: "users_role_fkey",
                schema: "public",
                table: "users",
                column: "role",
                principalSchema: "public",
                principalTable: "roles",
                principalColumn: "code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "risk_tasks_status_fkey",
                schema: "public",
                table: "risk_tasks");

            migrationBuilder.DropForeignKey(
                name: "users_role_fkey",
                schema: "public",
                table: "users");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "public");

            migrationBuilder.DropTable(
                name: "statuses",
                schema: "public");

            migrationBuilder.AddCheckConstraint(
                name: "users_role_check",
                schema: "public",
                table: "users",
                sql: "role IN ('Analyst', 'Coordinator', 'SysAdmin')");

            migrationBuilder.AddCheckConstraint(
                name: "risk_tasks_status_check",
                schema: "public",
                table: "risk_tasks",
                sql: "status IN ('New', 'InProgress', 'Closed', 'Cancelled')");
        }
    }
}
