using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class TenantAutoReplySettingsConfiguration : IEntityTypeConfiguration<TenantAutoReplySettings>
{
    public void Configure(EntityTypeBuilder<TenantAutoReplySettings> builder)
    {
        builder.ToTable("TenantAutoReplySettings", "broadcasting");
        builder.HasKey(settings => settings.TenantId);
        builder.Property(settings => settings.WelcomeReplyText).HasMaxLength(4096).IsRequired();
        builder.Property(settings => settings.QuoteKeyword).HasMaxLength(64).IsRequired();
        builder.Property(settings => settings.QuoteReplyText).HasMaxLength(4096).IsRequired();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(settings => settings.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}
