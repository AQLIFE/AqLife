using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261210120000_AddBlogAccessRecords")]
public partial class AddBlogAccessRecords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BlogAccessRecords",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                FileUID = table.Column<Guid>(type: "uuid", nullable: false),
                AccountUID = table.Column<Guid>(type: "uuid", nullable: true),
                EventType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                IPAddress = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                UserAgent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_BlogAccessRecords", x => x.UID));

        migrationBuilder.CreateIndex(
            name: "IX_BlogAccessRecords_FileUID_OccurredAt",
            table: "BlogAccessRecords",
            columns: new[] { "FileUID", "OccurredAt" });
        migrationBuilder.CreateIndex(
            name: "IX_BlogAccessRecords_IPAddress_OccurredAt",
            table: "BlogAccessRecords",
            columns: new[] { "IPAddress", "OccurredAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "BlogAccessRecords");
}
