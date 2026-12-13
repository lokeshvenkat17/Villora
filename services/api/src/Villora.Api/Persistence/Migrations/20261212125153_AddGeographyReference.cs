using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villora.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGeographyReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "geo");

            migrationBuilder.CreateTable(
                name: "import_revisions",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    adapter_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    base_revision_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    @operator = table.Column<string>(name: "operator", type: "character varying(128)", maxLength: 128, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    correlation_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    promoted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    summary_json = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_revisions", x => x.id);
                    table.ForeignKey(
                        name: "FK_import_revisions_import_revisions_base_revision_id",
                        column: x => x.base_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "entity_changes",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lgd_code = table.Column<string>(type: "character varying(33)", maxLength: 33, nullable: false),
                    change_kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    details_json = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entity_changes", x => x.id);
                    table.ForeignKey(
                        name: "FK_entity_changes_import_revisions_revision_id",
                        column: x => x.revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_source_files",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    file_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    bytes = table.Column<long>(type: "bigint", nullable: false),
                    report_title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    generated_as_displayed = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_source_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_import_source_files_import_revisions_revision_id",
                        column: x => x.revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reference_heads",
                schema: "geo",
                columns: table => new
                {
                    scope = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_heads", x => x.scope);
                    table.ForeignKey(
                        name: "FK_reference_heads_import_revisions_revision_id",
                        column: x => x.revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "states",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    state_or_ut = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    census_2001_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    census_2011_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    lgd_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    lgd_version = table.Column<int>(type: "integer", nullable: false),
                    name_en = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    name_local = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    name_local_script = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    present_in_source = table.Column<bool>(type: "boolean", nullable: false),
                    first_seen_revision_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_states", x => x.id);
                    table.ForeignKey(
                        name: "FK_states_import_revisions_first_seen_revision_id",
                        column: x => x.first_seen_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "districts",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    census_2001_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    census_2011_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    lgd_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    lgd_version = table.Column<int>(type: "integer", nullable: false),
                    name_en = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    name_local = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    name_local_script = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    present_in_source = table.Column<bool>(type: "boolean", nullable: false),
                    first_seen_revision_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_districts", x => x.id);
                    table.ForeignKey(
                        name: "FK_districts_import_revisions_first_seen_revision_id",
                        column: x => x.first_seen_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_districts_states_state_id",
                        column: x => x.state_id,
                        principalSchema: "geo",
                        principalTable: "states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "local_bodies",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    body_type_code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    body_type_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    parent_local_body_id = table.Column<Guid>(type: "uuid", nullable: true),
                    lgd_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    lgd_version = table.Column<int>(type: "integer", nullable: false),
                    name_en = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    name_local = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    name_local_script = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    present_in_source = table.Column<bool>(type: "boolean", nullable: false),
                    first_seen_revision_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_local_bodies", x => x.id);
                    table.ForeignKey(
                        name: "FK_local_bodies_import_revisions_first_seen_revision_id",
                        column: x => x.first_seen_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_local_bodies_local_bodies_parent_local_body_id",
                        column: x => x.parent_local_body_id,
                        principalSchema: "geo",
                        principalTable: "local_bodies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_local_bodies_states_state_id",
                        column: x => x.state_id,
                        principalSchema: "geo",
                        principalTable: "states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "subdistricts",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    district_id = table.Column<Guid>(type: "uuid", nullable: false),
                    census_2001_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    census_2011_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    lgd_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    lgd_version = table.Column<int>(type: "integer", nullable: false),
                    name_en = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    name_local = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    name_local_script = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    present_in_source = table.Column<bool>(type: "boolean", nullable: false),
                    first_seen_revision_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subdistricts", x => x.id);
                    table.ForeignKey(
                        name: "FK_subdistricts_districts_district_id",
                        column: x => x.district_id,
                        principalSchema: "geo",
                        principalTable: "districts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_subdistricts_import_revisions_first_seen_revision_id",
                        column: x => x.first_seen_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "revenue_villages",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    subdistrict_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lgd_status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    census_2001_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    census_2011_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    lgd_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    lgd_version = table.Column<int>(type: "integer", nullable: false),
                    name_en = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    name_local = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    name_local_script = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    present_in_source = table.Column<bool>(type: "boolean", nullable: false),
                    first_seen_revision_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revenue_villages", x => x.id);
                    table.ForeignKey(
                        name: "FK_revenue_villages_import_revisions_first_seen_revision_id",
                        column: x => x.first_seen_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revenue_villages_subdistricts_subdistrict_id",
                        column: x => x.subdistrict_id,
                        principalSchema: "geo",
                        principalTable: "subdistricts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "village_local_body_coverage",
                schema: "geo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    village_id = table.Column<Guid>(type: "uuid", nullable: false),
                    local_body_id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_seen_revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ended_in_revision_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_village_local_body_coverage", x => x.id);
                    table.ForeignKey(
                        name: "FK_village_local_body_coverage_import_revisions_ended_in_revis~",
                        column: x => x.ended_in_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_village_local_body_coverage_import_revisions_first_seen_rev~",
                        column: x => x.first_seen_revision_id,
                        principalSchema: "geo",
                        principalTable: "import_revisions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_village_local_body_coverage_local_bodies_local_body_id",
                        column: x => x.local_body_id,
                        principalSchema: "geo",
                        principalTable: "local_bodies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_village_local_body_coverage_revenue_villages_village_id",
                        column: x => x.village_id,
                        principalSchema: "geo",
                        principalTable: "revenue_villages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_districts_first_seen_revision_id",
                schema: "geo",
                table: "districts",
                column: "first_seen_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_districts_lgd_code",
                schema: "geo",
                table: "districts",
                column: "lgd_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_districts_state_id",
                schema: "geo",
                table: "districts",
                column: "state_id");

            migrationBuilder.CreateIndex(
                name: "IX_entity_changes_entity_kind_entity_id",
                schema: "geo",
                table: "entity_changes",
                columns: new[] { "entity_kind", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_entity_changes_revision_id",
                schema: "geo",
                table: "entity_changes",
                column: "revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_revisions_base_revision_id",
                schema: "geo",
                table: "import_revisions",
                column: "base_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_revisions_scope_sequence",
                schema: "geo",
                table: "import_revisions",
                columns: new[] { "scope", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_import_source_files_revision_id_role",
                schema: "geo",
                table: "import_source_files",
                columns: new[] { "revision_id", "role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_local_bodies_body_type_code_parent_local_body_id",
                schema: "geo",
                table: "local_bodies",
                columns: new[] { "body_type_code", "parent_local_body_id" });

            migrationBuilder.CreateIndex(
                name: "IX_local_bodies_first_seen_revision_id",
                schema: "geo",
                table: "local_bodies",
                column: "first_seen_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_local_bodies_lgd_code",
                schema: "geo",
                table: "local_bodies",
                column: "lgd_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_local_bodies_parent_local_body_id",
                schema: "geo",
                table: "local_bodies",
                column: "parent_local_body_id");

            migrationBuilder.CreateIndex(
                name: "IX_local_bodies_state_id",
                schema: "geo",
                table: "local_bodies",
                column: "state_id");

            migrationBuilder.CreateIndex(
                name: "IX_reference_heads_revision_id",
                schema: "geo",
                table: "reference_heads",
                column: "revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_revenue_villages_first_seen_revision_id",
                schema: "geo",
                table: "revenue_villages",
                column: "first_seen_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_revenue_villages_lgd_code",
                schema: "geo",
                table: "revenue_villages",
                column: "lgd_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_revenue_villages_subdistrict_id_name_en",
                schema: "geo",
                table: "revenue_villages",
                columns: new[] { "subdistrict_id", "name_en" });

            migrationBuilder.CreateIndex(
                name: "IX_states_first_seen_revision_id",
                schema: "geo",
                table: "states",
                column: "first_seen_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_states_lgd_code",
                schema: "geo",
                table: "states",
                column: "lgd_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subdistricts_district_id_name_en",
                schema: "geo",
                table: "subdistricts",
                columns: new[] { "district_id", "name_en" });

            migrationBuilder.CreateIndex(
                name: "IX_subdistricts_first_seen_revision_id",
                schema: "geo",
                table: "subdistricts",
                column: "first_seen_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_subdistricts_lgd_code",
                schema: "geo",
                table: "subdistricts",
                column: "lgd_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_village_local_body_coverage_ended_in_revision_id",
                schema: "geo",
                table: "village_local_body_coverage",
                column: "ended_in_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_village_local_body_coverage_first_seen_revision_id",
                schema: "geo",
                table: "village_local_body_coverage",
                column: "first_seen_revision_id");

            migrationBuilder.CreateIndex(
                name: "IX_village_local_body_coverage_local_body_id",
                schema: "geo",
                table: "village_local_body_coverage",
                column: "local_body_id");

            migrationBuilder.CreateIndex(
                name: "IX_village_local_body_coverage_village_id_local_body_id",
                schema: "geo",
                table: "village_local_body_coverage",
                columns: new[] { "village_id", "local_body_id" },
                unique: true,
                filter: "ended_in_revision_id IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "entity_changes",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "import_source_files",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "reference_heads",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "village_local_body_coverage",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "local_bodies",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "revenue_villages",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "subdistricts",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "districts",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "states",
                schema: "geo");

            migrationBuilder.DropTable(
                name: "import_revisions",
                schema: "geo");
        }
    }
}
