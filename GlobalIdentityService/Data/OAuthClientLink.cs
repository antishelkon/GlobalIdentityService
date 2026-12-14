using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GlobalIdentityService.Data;

public sealed class OAuthClientLink
{
    public required string OpenIddictApplicationId { get; init; }
    public required long ApplicationId { get; init; }
}

public sealed class OAuthClientLinkConfiguration : IEntityTypeConfiguration<OAuthClientLink>
{
    public void Configure(EntityTypeBuilder<OAuthClientLink> entity)
    {
        entity.ToTable("application_client", "openiddict", t => t.ExcludeFromMigrations());
        entity.HasKey(x => x.OpenIddictApplicationId);
        entity.Property(x => x.OpenIddictApplicationId)
            .HasColumnName("openiddict_application_id").ValueGeneratedNever();
        entity.Property(x => x.ApplicationId).HasColumnName("application_id");
    }
}
