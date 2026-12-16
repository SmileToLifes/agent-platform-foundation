using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agents.EntityFrameworkCore.Migrations
{
    /// <summary>创建智能体主表及其查询索引的初始 PostgreSQL 迁移。</summary>
    public partial class InitialAgents : Migration
    {
        /// <summary>创建智能体主表及未删除记录的唯一索引与所有者查询索引。</summary>
        /// <param name="migrationBuilder">收集本次架构变更的迁移构建器。</param>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "agent");

            migrationBuilder.CreateTable(
                name: "agent_info",
                schema: "agent",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_info", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agent_owner_active",
                schema: "agent",
                table: "agent_info",
                columns: new[] { "workspace_id", "owner_id", "code" },
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_agent_code_active",
                schema: "agent",
                table: "agent_info",
                columns: new[] { "workspace_id", "code" },
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <summary>回退初始迁移并删除智能体主表，执行前需确认表中数据已备份。</summary>
        /// <param name="migrationBuilder">收集本次架构变更的迁移构建器。</param>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_info",
                schema: "agent");
        }
    }
}
