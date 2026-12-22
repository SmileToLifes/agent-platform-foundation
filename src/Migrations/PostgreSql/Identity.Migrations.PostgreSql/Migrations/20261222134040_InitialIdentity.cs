using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Migrations.PostgreSql.Migrations
{
    /// <summary>初始化平台账号、登录身份、个人空间和身份事件。</summary>
    public partial class InitialIdentity : Migration
    {
        /// <summary>创建身份模块的表、外键和防止重复绑定的唯一索引。</summary>
        /// <param name="migrationBuilder">收集身份初始化操作的迁移构建器。</param>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "iam");

            migrationBuilder.CreateTable(
                name: "outbox",
                schema: "iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_account",
                schema: "iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_account", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_identity",
                schema: "iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_code = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    external_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_identity", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_identity_user_account_user_id",
                        column: x => x.user_id,
                        principalSchema: "iam",
                        principalTable: "user_account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workspace",
                schema: "iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workspace", x => x.id);
                    table.ForeignKey(
                        name: "FK_workspace_user_account_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "iam",
                        principalTable: "user_account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_outbox_workspace_id_created_at",
                schema: "iam",
                table: "outbox",
                columns: new[] { "workspace_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_user_identity_provider_code_external_id",
                schema: "iam",
                table: "user_identity",
                columns: new[] { "provider_code", "external_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_identity_user_id_provider_code",
                schema: "iam",
                table: "user_identity",
                columns: new[] { "user_id", "provider_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workspace_owner_id",
                schema: "iam",
                table: "workspace",
                column: "owner_id",
                unique: true);
        }

        /// <summary>移除身份绑定、个人空间、账号和事件表，回退前须备份数据。</summary>
        /// <param name="migrationBuilder">收集身份回退操作的迁移构建器。</param>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbox",
                schema: "iam");

            migrationBuilder.DropTable(
                name: "user_identity",
                schema: "iam");

            migrationBuilder.DropTable(
                name: "workspace",
                schema: "iam");

            migrationBuilder.DropTable(
                name: "user_account",
                schema: "iam");
        }
    }
}
