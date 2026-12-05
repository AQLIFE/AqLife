using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261205130000_AddTotpMfa")]
public partial class AddTotpMfa : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AccountMfa",
            columns: table => new
            {
                AccountUID = table.Column<Guid>(type: "uuid", nullable: false),
                SecretProtected = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                PendingSecretProtected = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                LastTotpStep = table.Column<long>(type: "bigint", nullable: true),
                RecoveryCodesJson = table.Column<string>(type: "text", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountMfa", x => x.AccountUID);
                table.ForeignKey(
                    name: "FK_AccountMfa_Accounts_AccountUID",
                    column: x => x.AccountUID,
                    principalTable: "Accounts",
                    principalColumn: "UID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MfaChallenges",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                ChallengeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                AccountUID = table.Column<Guid>(type: "uuid", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MfaChallenges", x => x.UID);
                table.ForeignKey(
                    name: "FK_MfaChallenges_Accounts_AccountUID",
                    column: x => x.AccountUID,
                    principalTable: "Accounts",
                    principalColumn: "UID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MfaChallenges_AccountUID",
            table: "MfaChallenges",
            column: "AccountUID");

        migrationBuilder.CreateIndex(
            name: "IX_MfaChallenges_ChallengeHash",
            table: "MfaChallenges",
            column: "ChallengeHash",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "MfaChallenges");
        migrationBuilder.DropTable(name: "AccountMfa");
    }
}
