using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WeeklyCalendar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    color = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    archived_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    category_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    starts_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ends_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plans", x => x.id);
                    table.CheckConstraint("CK_plans_end_after_start", "[ends_at] > [starts_at]");
                    table.CheckConstraint("CK_plans_title", "LEN(TRIM([title])) > 0");
                    table.ForeignKey(
                        name: "FK_plans_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "plan_revisions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    plan_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    revision_no = table.Column<int>(type: "int", nullable: false),
                    action = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    snapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plan_revisions", x => x.id);
                    table.CheckConstraint("CK_plan_revisions_action", "[action] IN ('created','updated','deleted')");
                    table.CheckConstraint("CK_plan_revisions_number", "[revision_no] > 0");
                    table.CheckConstraint("CK_plan_revisions_snapshot", "ISJSON([snapshot]) = 1");
                    table.ForeignKey(
                        name: "FK_plan_revisions_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "categories",
                columns: new[] { "id", "archived_at", "color", "name" },
                values: new object[,]
                {
                    { new Guid("019ab000-0000-7000-8000-000000000001"), null, "#5363C5", "งาน" },
                    { new Guid("019ab000-0000-7000-8000-000000000002"), null, "#247C59", "สุขภาพ" },
                    { new Guid("019ab000-0000-7000-8000-000000000003"), null, "#A34375", "ส่วนตัว" },
                    { new Guid("019ab000-0000-7000-8000-000000000004"), null, "#9A531D", "การเรียนรู้" }
                });

            migrationBuilder.CreateIndex(
                name: "UX_plan_revisions_number",
                table: "plan_revisions",
                columns: new[] { "plan_id", "revision_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_plans_category_id",
                table: "plans",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_plans_week",
                table: "plans",
                columns: new[] { "deleted_at", "starts_at" })
                .Annotation("SqlServer:Include", new[] { "ends_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "plan_revisions");

            migrationBuilder.DropTable(
                name: "plans");

            migrationBuilder.DropTable(
                name: "categories");
        }
    }
}
