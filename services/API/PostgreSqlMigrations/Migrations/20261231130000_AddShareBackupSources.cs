using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261231130000_AddShareBackupSources")]
public partial class AddShareBackupSources : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ShareBackupSources",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                ShareId = table.Column<Guid>(type: "uuid", nullable: false),
                AccessMethod = table.Column<int>(type: "integer", nullable: false),
                BackupUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Priority = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShareBackupSources", x => x.UID);
                table.ForeignKey(
                    name: "FK_ShareBackupSources_Shares_ShareId",
                    column: x => x.ShareId,
                    principalTable: "Shares",
                    principalColumn: "UID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ShareBackupSources_ShareId_Priority",
            table: "ShareBackupSources",
            columns: new[] { "ShareId", "Priority" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "ShareBackupSources");
}
