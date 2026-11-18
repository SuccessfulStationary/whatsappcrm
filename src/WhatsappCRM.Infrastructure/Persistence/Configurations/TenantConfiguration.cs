using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants", "tenancy");

        builder.HasKey(tenant => tenant.Id);

        builder.Property(tenant => tenant.WabaId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(tenant => tenant.PhoneNumberId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(tenant => tenant.AccessTokenReference)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(tenant => tenant.MessagingTier)
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(tenant => tenant.MessagingLimitTierRaw)
            .HasMaxLength(64);

        builder.Property(tenant => tenant.PhoneNumberQualityRating)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(tenant => tenant.PhoneNumberQualityRatingRaw)
            .HasMaxLength(64);

        builder.Property(tenant => tenant.PhoneNumberStatusLastSyncError)
            .HasMaxLength(1024);

        builder.HasIndex(tenant => tenant.WabaId)
            .IsUnique();

        builder.HasIndex(tenant => tenant.PhoneNumberId)
            .IsUnique();
    }
}
