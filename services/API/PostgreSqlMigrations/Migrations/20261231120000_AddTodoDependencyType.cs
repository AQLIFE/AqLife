using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261231120000_AddTodoDependencyType")]
public partial class AddTodoDependencyType : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "Type", table: "TodoDependencies", type: "integer", nullable: false, defaultValue: 0);
        migrationBuilder.DropIndex(name: "IX_TodoDependencies_PredecessorId_SuccessorId", table: "TodoDependencies");
        migrationBuilder.CreateIndex(name: "IX_TodoDependencies_PredecessorId_SuccessorId_Type", table: "TodoDependencies", columns: new[] { "PredecessorId", "SuccessorId", "Type" }, unique: true);

        migrationBuilder.DropIndex(name: "IX_TodoDependencies_SuccessorId", table: "TodoDependencies");
        migrationBuilder.CreateIndex(name: "IX_TodoDependencies_SuccessorId", table: "TodoDependencies", column: "SuccessorId", unique: true, filter: "\"Type\" = 1");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_TodoDependencies_PredecessorId_SuccessorId_Type", table: "TodoDependencies");
        migrationBuilder.DropIndex(name: "IX_TodoDependencies_SuccessorId", table: "TodoDependencies");
        migrationBuilder.CreateIndex(name: "IX_TodoDependencies_SuccessorId", table: "TodoDependencies", column: "SuccessorId");
        migrationBuilder.DropColumn(name: "Type", table: "TodoDependencies");
        migrationBuilder.CreateIndex(name: "IX_TodoDependencies_PredecessorId_SuccessorId", table: "TodoDependencies", columns: new[] { "PredecessorId", "SuccessorId" }, unique: true);
    }
}
