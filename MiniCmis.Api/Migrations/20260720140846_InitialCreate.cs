using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MiniCmis.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CmisObjects",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    TypeId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ParentFolderId = table.Column<string>(type: "text", nullable: true),
                    BaseType = table.Column<string>(type: "text", nullable: false),
                    ContentStreamRef = table.Column<string>(type: "text", nullable: true),
                    MimeType = table.Column<string>(type: "text", nullable: true),
                    Length = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CmisObjects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CmisObjects_CmisObjects_ParentFolderId",
                        column: x => x.ParentFolderId,
                        principalTable: "CmisObjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ObjectTypes",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    BaseType = table.Column<string>(type: "text", nullable: false),
                    ParentTypeId = table.Column<string>(type: "text", nullable: true),
                    DisplayName = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObjectTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ObjectTypes_ObjectTypes_ParentTypeId",
                        column: x => x.ParentTypeId,
                        principalTable: "ObjectTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ObjectProperties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ObjectId = table.Column<string>(type: "text", nullable: false),
                    PropertyDefId = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    CmisObjectId = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObjectProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ObjectProperties_CmisObjects_CmisObjectId",
                        column: x => x.CmisObjectId,
                        principalTable: "CmisObjects",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PropertyDefinitions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    TypeId = table.Column<string>(type: "text", nullable: false),
                    LocalName = table.Column<string>(type: "text", nullable: false),
                    DataType = table.Column<string>(type: "text", nullable: false),
                    Cardinality = table.Column<string>(type: "text", nullable: false),
                    Updatability = table.Column<string>(type: "text", nullable: false),
                    Required = table.Column<bool>(type: "boolean", nullable: false),
                    Queryable = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropertyDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PropertyDefinitions_ObjectTypes_TypeId",
                        column: x => x.TypeId,
                        principalTable: "ObjectTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CmisObjects_ParentFolderId",
                table: "CmisObjects",
                column: "ParentFolderId");

            migrationBuilder.CreateIndex(
                name: "IX_ObjectProperties_CmisObjectId",
                table: "ObjectProperties",
                column: "CmisObjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ObjectProperties_ObjectId_PropertyDefId",
                table: "ObjectProperties",
                columns: new[] { "ObjectId", "PropertyDefId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ObjectTypes_ParentTypeId",
                table: "ObjectTypes",
                column: "ParentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_PropertyDefinitions_TypeId",
                table: "PropertyDefinitions",
                column: "TypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ObjectProperties");

            migrationBuilder.DropTable(
                name: "PropertyDefinitions");

            migrationBuilder.DropTable(
                name: "CmisObjects");

            migrationBuilder.DropTable(
                name: "ObjectTypes");
        }
    }
}
