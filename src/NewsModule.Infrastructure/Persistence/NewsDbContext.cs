using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NewsModule.Domain.Entities;
using NewsModule.Infrastructure.Identity;

namespace NewsModule.Infrastructure.Persistence;

public class NewsDbContext : IdentityDbContext<ApplicationUser>
{
    public NewsDbContext(DbContextOptions<NewsDbContext> options)
        : base(options)
    {
    }

    public DbSet<News> News => Set<News>();

    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        builder.Entity<News>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(220).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(500).IsRequired();
            e.Property(x => x.Content).IsRequired();
            e.Property(x => x.CoverImageFile).HasMaxLength(100);
            e.Property(x => x.CreatedById).HasMaxLength(450).IsRequired();
            e.Property(x => x.CreatedByName).HasMaxLength(256).IsRequired();
            e.Property(x => x.UpdatedById).HasMaxLength(450);
            e.Property(x => x.UpdatedByName).HasMaxLength(256);
            e.Property(x => x.DeletedByName).HasMaxLength(256);

            e.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.Status, x.PublishedAtUtc });
            e.HasIndex(x => x.CategoryId);

            // М'яке видалення: видалені новини приховані у всіх запитах, крім явного IgnoreQueryFilters().
            e.HasQueryFilter(x => !x.IsDeleted);
        });
    }
}
