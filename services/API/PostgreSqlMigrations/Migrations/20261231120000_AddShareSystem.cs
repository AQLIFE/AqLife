using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261231120000_AddShareSystem")]
public partial class AddShareSystem : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Shares",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Creator = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                ContentType = table.Column<int>(type: "integer", nullable: false),
                Platform = table.Column<int>(type: "integer", nullable: false),
                OriginalUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                SharedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Description = table.Column<string>(type: "text", nullable: true),
                CoverUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                CoverSourceUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                CoverUpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Shares", x => x.UID));

        migrationBuilder.CreateIndex(
            name: "IX_Shares_SharedAt",
            table: "Shares",
            column: "SharedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Shares_ContentType_Platform",
            table: "Shares",
            columns: new[] { "ContentType", "Platform" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "Shares");
}
