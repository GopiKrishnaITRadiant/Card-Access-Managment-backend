using CardAccessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CardAccessManagement.Infrastructure.Data.Configurations;

public abstract class NamedActiveEntityConfiguration<TEntity>
    : IEntityTypeConfiguration<TEntity>
    where TEntity : class, INamedActiveEntity
{
    public virtual void Configure(EntityTypeBuilder<TEntity> builder)
    {
        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);
    }
}