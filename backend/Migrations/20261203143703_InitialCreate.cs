using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "public");

            migrationBuilder.CreateTable(
                name: "service_accounts",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    sam_account_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    owner_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    related_systems = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    is_privileged = table.Column<bool>(type: "boolean", nullable: false),
                    password_never_expires = table.Column<bool>(type: "boolean", nullable: false),
                    is_gmsa_compatible = table.Column<bool>(type: "boolean", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("service_accounts_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    login = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    password_hash = table.Column<string>(type: "varchar", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("users_pkey", x => x.id);
                    table.CheckConstraint("users_role_check", "role IN ('Analyst', 'Coordinator', 'SysAdmin')");
                });

            migrationBuilder.CreateTable(
                name: "risk_tasks",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "New"),
                    service_account_id = table.Column<int>(type: "integer", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    assignee_user_id = table.Column<int>(type: "integer", nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    result = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("risk_tasks_pkey", x => x.id);
                    table.CheckConstraint("risk_tasks_assignee_check", "assignee_user_id IS DISTINCT FROM created_by_user_id");
                    table.CheckConstraint("risk_tasks_closed_result_check", "status <> 'Closed' OR NULLIF(btrim(result), '') IS NOT NULL");
                    table.CheckConstraint("risk_tasks_description_check", "char_length(btrim(description)) BETWEEN 10 AND 500");
                    table.CheckConstraint("risk_tasks_in_progress_assignee_check", "status <> 'InProgress' OR assignee_user_id IS NOT NULL");
                    table.CheckConstraint("risk_tasks_status_check", "status IN ('New', 'InProgress', 'Closed', 'Cancelled')");
                    table.CheckConstraint("risk_tasks_title_check", "char_length(btrim(title)) BETWEEN 5 AND 80");
                    table.ForeignKey(
                        name: "risk_tasks_assignee_user_id_fkey",
                        column: x => x.assignee_user_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "risk_tasks_created_by_user_id_fkey",
                        column: x => x.created_by_user_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "risk_tasks_service_account_id_fkey",
                        column: x => x.service_account_id,
                        principalSchema: "public",
                        principalTable: "service_accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "task_history",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    task_id = table.Column<int>(type: "integer", nullable: false),
                    changed_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    old_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    new_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("task_history_pkey", x => x.id);
                    table.CheckConstraint("task_history_action_check", "action IN ('Created', 'Assigned', 'StatusChanged')");
                    table.ForeignKey(
                        name: "task_history_changed_by_user_id_fkey",
                        column: x => x.changed_by_user_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "task_history_task_id_fkey",
                        column: x => x.task_id,
                        principalSchema: "public",
                        principalTable: "risk_tasks",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "risk_tasks_number_key",
                schema: "public",
                table: "risk_tasks",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "risk_tasks_service_account_id_idx",
                schema: "public",
                table: "risk_tasks",
                column: "service_account_id");

            migrationBuilder.CreateIndex(
                name: "risk_tasks_status_idx",
                schema: "public",
                table: "risk_tasks",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "service_accounts_sam_account_name_key",
                schema: "public",
                table: "service_accounts",
                column: "sam_account_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "users_login_key",
                schema: "public",
                table: "users",
                column: "login",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "task_history",
                schema: "public");

            migrationBuilder.DropTable(
                name: "risk_tasks",
                schema: "public");

            migrationBuilder.DropTable(
                name: "users",
                schema: "public");

            migrationBuilder.DropTable(
                name: "service_accounts",
                schema: "public");
        }
    }
}
