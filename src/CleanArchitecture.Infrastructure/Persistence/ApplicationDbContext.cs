
using CleanArchitecture.Application.Interfaces;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CleanArchitecture.Domain.Common;
using System.Reflection;

namespace CleanArchitecture.Infrastructure.Persistence;
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ICurrentUserService _currentUser;
    public long? CurrentTenantId => _currentUser.TenantId;
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantMember> TenantMembers => Set<TenantMember>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(x => x.Address)
                .HasMaxLength(500);

            entity.Property(x => x.Gender)
                .HasMaxLength(20);

            entity.Property(x => x.ProfileImageUrl)
                .HasMaxLength(1000);

            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<UserProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Tenant>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Slug)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasIndex(x => x.Slug)
                .IsUnique();
        });

        builder.Entity<TenantMember>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.HasIndex(x => new { x.TenantId, x.UserId })
                .IsUnique();

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        ApplyTenantQueryFilters(builder);
    }


    private void ApplyTenantRules()
    {
        var tenantId = CurrentTenantId;

        if (!tenantId.HasValue)
            throw new UnauthorizedAccessException(
                "No active tenant selected.");

        var entries = ChangeTracker
            .Entries<ITenantEntity>();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.TenantId = tenantId.Value;
                    break;

                case EntityState.Modified:
                case EntityState.Deleted:

                    var originalTenantId = entry
                        .Property(x => x.TenantId)
                        .OriginalValue;

                    var currentTenantId = entry
                        .Property(x => x.TenantId)
                        .CurrentValue;

                    if (originalTenantId != tenantId.Value ||
                        currentTenantId != tenantId.Value)
                    {
                        throw new UnauthorizedAccessException(
                            "You cannot modify data from another tenant.");
                    }

                    break;
            }
        }
    }

    private void ApplyTenantQueryFilters(ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(ApplicationDbContext)
     .GetMethod(
         nameof(SetTenantQueryFilter),
         BindingFlags.NonPublic | BindingFlags.Instance)!
     .MakeGenericMethod(entityType.ClrType);

                method.Invoke(this, new object[] { builder });
            }
        }
    }
    public override int SaveChanges()
    {
        ApplyTenantRules();

        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ApplyTenantRules();

        return base.SaveChangesAsync(cancellationToken);
    }
    private void SetTenantQueryFilter<TEntity>(
        ModelBuilder builder)
        where TEntity : class, ITenantEntity
    {
        builder.Entity<TEntity>()
            .HasQueryFilter(x =>
                CurrentTenantId.HasValue &&
                x.TenantId == CurrentTenantId.Value);
    }
  
}
