using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
{
    public void Configure(EntityTypeBuilder<Campaign> builder)
    {
        builder.ToTable("Campaigns", "broadcasting");

        builder.HasKey(campaign => campaign.Id);
        builder.HasAlternateKey(campaign => new { campaign.TenantId, campaign.Id });

        builder.Property(campaign => campaign.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(campaign => campaign.FailureReason)
            .HasMaxLength(1024);

        builder.Property(campaign => campaign.TemplateComponentsJson).IsRequired();
        builder.Property(campaign => campaign.MetaTemplateIdSnapshot).HasMaxLength(128).IsRequired();
        builder.Property(campaign => campaign.TemplateNameSnapshot).HasMaxLength(128).IsRequired();
        builder.Property(campaign => campaign.TemplateLanguageSnapshot).HasMaxLength(16).IsRequired();
        builder.Property(campaign => campaign.TemplateDefinitionSnapshotJson).IsRequired();

        builder.HasIndex(campaign => new
        {
            campaign.TenantId,
            campaign.Status,
            campaign.ScheduledTime
        });

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(campaign => campaign.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(campaign => campaign.MessageTemplate)
            .WithMany()
            .HasForeignKey(campaign => new { campaign.TenantId, campaign.MessageTemplateId })
            .HasPrincipalKey((MessageTemplate template) => new { template.TenantId, template.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
