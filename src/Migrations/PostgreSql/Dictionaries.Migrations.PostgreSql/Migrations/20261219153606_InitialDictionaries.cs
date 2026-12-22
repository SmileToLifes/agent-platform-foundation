using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dictionaries.Migrations.PostgreSql.Migrations
{
    /// <summary>初始化动态字典定义、选项和事务发件箱。</summary>
    public partial class InitialDictionaries : Migration
    {
        /// <summary>创建字典表、关联约束、查询索引和事件发件箱。</summary>
        /// <param name="migrationBuilder">收集字典初始化操作的迁移构建器。</param>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dictionaries");

            migrationBuilder.CreateTable(
                name: "dictionary_definition",
                schema: "dictionaries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dictionary_definition", x => x.id);
                    table.UniqueConstraint("AK_dictionary_definition_workspace_id_id", x => new { x.workspace_id, x.id });
                    table.CheckConstraint("ck_definition", "code ~ '^[a-z][a-z0-9_]{0,63}$' AND name ~ '[^[:space:]]' AND row_version > 0");
                });

            migrationBuilder.CreateTable(
                name: "outbox",
                schema: "dictionaries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    payload = table.Column<string>(type: "text", nullable: false),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "dictionary_item",
                schema: "dictionaries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: false),
                    dictionary_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dictionary_item", x => x.id);
                    table.CheckConstraint("ck_item", "code ~ '^[a-z][a-z0-9_]{0,63}$' AND name ~ '[^[:space:]]' AND row_version > 0 AND sort_order >= 0");
                    table.ForeignKey(
                        name: "FK_dictionary_item_dictionary_definition_workspace_id_dictiona~",
                        columns: x => new { x.workspace_id, x.dictionary_id },
                        principalSchema: "dictionaries",
                        principalTable: "dictionary_definition",
                        principalColumns: new[] { "workspace_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dictionary_definition_workspace_id_code",
                schema: "dictionaries",
                table: "dictionary_definition",
                columns: new[] { "workspace_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dictionary_item_workspace_id_dictionary_id_code",
                schema: "dictionaries",
                table: "dictionary_item",
                columns: new[] { "workspace_id", "dictionary_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dictionary_item_workspace_id_dictionary_id_is_enabled_sort_~",
                schema: "dictionaries",
                table: "dictionary_item",
                columns: new[] { "workspace_id", "dictionary_id", "is_enabled", "sort_order", "code" });

            migrationBuilder.CreateIndex(
                name: "IX_outbox_workspace_id_published_at_created_at",
                schema: "dictionaries",
                table: "outbox",
                columns: new[] { "workspace_id", "published_at", "created_at" });
        }

        /// <summary>删除字典选项、定义和事件发件箱，回退前须备份数据。</summary>
        /// <param name="migrationBuilder">收集字典回退操作的迁移构建器。</param>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dictionary_item",
                schema: "dictionaries");

            migrationBuilder.DropTable(
                name: "outbox",
                schema: "dictionaries");

            migrationBuilder.DropTable(
                name: "dictionary_definition",
                schema: "dictionaries");
        }
    }
}
