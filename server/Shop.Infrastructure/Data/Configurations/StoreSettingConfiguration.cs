using System;
using System.Collections.Generic;
using System.Text;

namespace Shop.Infrastructure.Data.Configurations
{
    public class StoreSettingConfiguration: IEntityTypeConfiguration<StoreSetting>
    {
        public void Configure(EntityTypeBuilder<StoreSetting> builder)
        {
            builder.ToTable("StoreSettings");
            builder.hasKey(s => s.Id);
            builder.Property(s => s.Key)
                .HasMaxLength(100);
            builder.Property(s=>s.Value)
            .IsRequired()
                .HasMaxLength(500);
        }
}
