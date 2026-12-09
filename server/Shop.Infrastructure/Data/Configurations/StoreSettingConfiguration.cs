using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Entities;


namespace Shop.Infrastructure.Data.Configurations
{
    public class StoreSettingConfiguration : IEntityTypeConfiguration<StoreSetting>
    {
        public void Configure(EntityTypeBuilder<StoreSetting> builder)
        {
            builder.ToTable("StoreSettings");
            builder.Property(s => s.Key)
                .HasMaxLength(100);
            builder.Property(s => s.Value)
            .IsRequired()
                .HasMaxLength(500);
            builder.HasKey(s => s.Key);
        }
    }
}
