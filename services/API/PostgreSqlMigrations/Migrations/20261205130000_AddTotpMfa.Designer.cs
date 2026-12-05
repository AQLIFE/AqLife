using AqLife.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PostgreSqlMigrations.Migrations;

[DbContext(typeof(AppStorage))]
[Migration("20261205130000_AddTotpMfa")]
public partial class AddTotpMfa
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "8.0.26")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        modelBuilder.Entity("AqLife.Domain.Entities.AccountMfaEntity", b =>
        {
            b.Property<Guid>("AccountUID").HasColumnType("uuid");
            b.Property<bool>("Enabled").HasColumnType("boolean");
            b.Property<long?>("LastTotpStep").HasColumnType("bigint");
            b.Property<string>("PendingSecretProtected").HasMaxLength(2048).HasColumnType("character varying(2048)");
            b.Property<string>("RecoveryCodesJson").IsRequired().HasColumnType("text");
            b.Property<string>("SecretProtected").HasMaxLength(2048).HasColumnType("character varying(2048)");
            b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("timestamp with time zone");
            b.HasKey("AccountUID");
            b.ToTable("AccountMfa");
        });

        modelBuilder.Entity("AqLife.Domain.Entities.MfaChallengeEntity", b =>
        {
            b.Property<Guid>("UID").ValueGeneratedOnAdd().HasColumnType("uuid");
            b.Property<int>("Attempts").HasColumnType("integer");
            b.Property<Guid>("AccountUID").HasColumnType("uuid");
            b.Property<string>("ChallengeHash").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)");
            b.Property<DateTimeOffset?>("ConsumedAt").HasColumnType("timestamp with time zone");
            b.Property<DateTimeOffset>("ExpiresAt").HasColumnType("timestamp with time zone");
            b.HasKey("UID");
            b.HasIndex("AccountUID");
            b.HasIndex("ChallengeHash").IsUnique();
            b.ToTable("MfaChallenges");
        });
    }
}
