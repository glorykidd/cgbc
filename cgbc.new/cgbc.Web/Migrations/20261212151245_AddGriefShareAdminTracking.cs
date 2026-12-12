using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace cgbc.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddGriefShareAdminTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAcknowledged",
                table: "GriefShareInterests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsRead",
                table: "GriefShareInterests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "GriefShareNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GriefShareInterestId = table.Column<int>(type: "INTEGER", nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GriefShareNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GriefShareNotes_GriefShareInterests_GriefShareInterestId",
                        column: x => x.GriefShareInterestId,
                        principalTable: "GriefShareInterests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GriefShareInterests_IsRead",
                table: "GriefShareInterests",
                column: "IsRead");

            migrationBuilder.CreateIndex(
                name: "IX_GriefShareNotes_GriefShareInterestId",
                table: "GriefShareNotes",
                column: "GriefShareInterestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GriefShareNotes");

            migrationBuilder.DropIndex(
                name: "IX_GriefShareInterests_IsRead",
                table: "GriefShareInterests");

            migrationBuilder.DropColumn(
                name: "IsAcknowledged",
                table: "GriefShareInterests");

            migrationBuilder.DropColumn(
                name: "IsRead",
                table: "GriefShareInterests");
        }
    }
}
