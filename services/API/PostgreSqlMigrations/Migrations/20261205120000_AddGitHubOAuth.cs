using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261205120000_AddGitHubOAuth")]
public partial class AddGitHubOAuth : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExternalLogins",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                AccountUID = table.Column<Guid>(type: "uuid", nullable: false),
                Provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ProviderUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ProviderLogin = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                LinkedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastUsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExternalLogins", x => x.UID);
                table.ForeignKey(
                    name: "FK_ExternalLogins_Accounts_AccountUID",
                    column: x => x.AccountUID,
                    principalTable: "Accounts",
                    principalColumn: "UID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "OAuthHandoffs",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                AccountUID = table.Column<Guid>(type: "uuid", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OAuthHandoffs", x => x.UID);
                table.ForeignKey(
                    name: "FK_OAuthHandoffs_Accounts_AccountUID",
                    column: x => x.AccountUID,
                    principalTable: "Accounts",
                    principalColumn: "UID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "OAuthTransactions",
            columns: table => new
            {
                UID = table.Column<Guid>(type: "uuid", nullable: false),
                StateHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CodeVerifier = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Purpose = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AccountUID = table.Column<Guid>(type: "uuid", nullable: true),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OAuthTransactions", x => x.UID);
                table.ForeignKey(
                    name: "FK_OAuthTransactions_Accounts_AccountUID",
                    column: x => x.AccountUID,
                    principalTable: "Accounts",
                    principalColumn: "UID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExternalLogins_AccountUID_Provider",
            table: "ExternalLogins",
            columns: new[] { "AccountUID", "Provider" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExternalLogins_Provider_ProviderUserId",
            table: "ExternalLogins",
            columns: new[] { "Provider", "ProviderUserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OAuthHandoffs_AccountUID",
            table: "OAuthHandoffs",
            column: "AccountUID");

        migrationBuilder.CreateIndex(
            name: "IX_OAuthHandoffs_CodeHash",
            table: "OAuthHandoffs",
            column: "CodeHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OAuthTransactions_AccountUID",
            table: "OAuthTransactions",
            column: "AccountUID");

        migrationBuilder.CreateIndex(
            name: "IX_OAuthTransactions_StateHash",
            table: "OAuthTransactions",
            column: "StateHash",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ExternalLogins");
        migrationBuilder.DropTable(name: "OAuthHandoffs");
        migrationBuilder.DropTable(name: "OAuthTransactions");
    }
}
