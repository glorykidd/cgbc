using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace cgbc.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddGriefShareInterest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GriefShareInterests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: true),
                    Phone = table.Column<string>(type: "TEXT", nullable: true),
                    PreferredMonth = table.Column<int>(type: "INTEGER", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GriefShareInterests", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GriefShareInterests_SubmittedAt",
                table: "GriefShareInterests",
                column: "SubmittedAt",
                descending: new bool[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GriefShareInterests");
        }
    }
}
