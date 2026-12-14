using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Data
{
    public class OpenIddictDbContext : DbContext
    {
        public OpenIddictDbContext(
            DbContextOptions<OpenIddictDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasDefaultSchema("openiddict");

            modelBuilder.ApplyConfiguration(new OAuthClientLinkConfiguration());
        }
    }
}