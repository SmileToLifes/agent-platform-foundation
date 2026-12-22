using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModelGateway.Migrations.PostgreSql.Migrations
{
    /// <summary>初始化模型调用用量明细及统计索引。</summary>
    public partial class InitialModelUsage : Migration
    {
        /// <summary>创建模型调用表和工作空间内的用量查询索引。</summary>
        /// <param name="migrationBuilder">收集模型用量初始化操作的迁移构建器。</param>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "model_gateway");

            migrationBuilder.CreateTable(
                name: "model_call",
                schema: "model_gateway",
                columns: table => new
                {
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    call_id = table.Column<Guid>(type: "uuid", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agent_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    agent_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    node_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    model_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    model_revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    success = table.Column<bool>(type: "boolean", nullable: false),
                    input_tokens = table.Column<long>(type: "bigint", nullable: true),
                    output_tokens = table.Column<long>(type: "bigint", nullable: true),
                    total_tokens = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_call", x => new { x.workspace_id, x.call_id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_model_call_workspace_id_agent_id_started_at",
                schema: "model_gateway",
                table: "model_call",
                columns: new[] { "workspace_id", "agent_id", "started_at" });

            migrationBuilder.CreateIndex(
                name: "IX_model_call_workspace_id_model_id_started_at",
                schema: "model_gateway",
                table: "model_call",
                columns: new[] { "workspace_id", "model_id", "started_at" });

            migrationBuilder.CreateIndex(
                name: "IX_model_call_workspace_id_started_at",
                schema: "model_gateway",
                table: "model_call",
                columns: new[] { "workspace_id", "started_at" });
        }

        /// <summary>删除模型调用明细表及其索引，回退前须备份用量数据。</summary>
        /// <param name="migrationBuilder">收集模型用量回退操作的迁移构建器。</param>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_call",
                schema: "model_gateway");
        }
    }
}
