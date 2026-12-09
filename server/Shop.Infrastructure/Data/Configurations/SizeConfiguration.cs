//.)D - 04, D - 11, D - 87("±1 הדימ" תפולחל רדסה תא עבוקש ידוחיי SortOrder - ו, ידוחיי םש: תודימה תלבט //
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Entities;

namespace Shop.Infrastructure.Data.Configurations;

public class SizeConfiguration : IEntityTypeConfiguration<Size>
{
    public void Configure(EntityTypeBuilder<Size> builder)
    {
        builder.ToTable("Sizes");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(s => s.Name).IsUnique();

 //       תרדגומ אלל "האבה הדימה" תא תוכפוה ויה םוקימ ותואב תודימ יתש //
        builder.HasIndex(s => s.SortOrder).IsUnique();
    }
}