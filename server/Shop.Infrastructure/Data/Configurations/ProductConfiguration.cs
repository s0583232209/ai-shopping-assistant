using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;
using Shop.Domain.Entities;

namespace Shop.Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(i => i.Id);
        builder.Property(c => c.Description)
            .IsRequired()
            .HasMaxLength(500);
        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);
        builder.Property(p => p.Price)
           .HasPrecision(10, 2);

        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Audience)
            .WithMany()
            .HasForeignKey(p => p.AudienceId)
            .OnDelete(DeleteBehavior.Restrict);

         var embeddingComparer = new ValueComparer<float[]?>(
             (a, b) => a == null ? b == null : b != null && a.SequenceEqual(b),
             v => v == null ? 0 : v.Length,
             v => v == null ? null : v.ToArray());

        builder.Property(p => p.Embedding)
            .HasColumnType("vector(1024)")
            .HasConversion(
                v => new Vector(v!),
                v => v.ToArray(),
                embeddingComparer);
    }
}