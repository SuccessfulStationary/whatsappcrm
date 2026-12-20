using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class CampaignRecipientConfiguration : IEntityTypeConfiguration<CampaignRecipient>
{
    public void Configure(EntityTypeBuilder<CampaignRecipient> builder)
    {
        builder.ToTable("CampaignRecipients", "broadcasting");

        builder.HasKey(recipient => recipient.Id);

        builder.Property(recipient => recipient.MetaMessageId)
            .HasMaxLength(128);

        builder.Property(recipient => recipient.ErrorCode).HasMaxLength(64);
        builder.Property(recipient => recipient.ErrorTitle).HasMaxLength(512);
        builder.Property(recipient => recipient.ErrorDetails).HasMaxLength(2048);
        builder.Property(recipient => recipient.RetryState).HasMaxLength(32).IsRequired();
        builder.Property(recipient => recipient.RetryStopReason).HasMaxLength(512);
        builder.HasIndex(recipient => new { recipient.RetryState, recipient.NextRetryAt });

        builder.Property(recipient => recipient.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(recipient => new
        {
            recipient.TenantId,
            recipient.CampaignId,
            recipient.Status
        });

        builder.HasIndex(recipient => new
        {
            recipient.TenantId,
            recipient.CampaignId,
            recipient.ContactId
        }).IsUnique();

        builder.HasIndex(recipient => new
        {
            recipient.TenantId,
            recipient.MetaMessageId
        });

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(recipient => recipient.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(recipient => recipient.Campaign)
            .WithMany(campaign => campaign.Recipients)
            .HasForeignKey(recipient => new { recipient.TenantId, recipient.CampaignId })
            .HasPrincipalKey((Campaign campaign) => new { campaign.TenantId, campaign.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(recipient => recipient.Contact)
            .WithMany()
            .HasForeignKey(recipient => new { recipient.TenantId, recipient.ContactId })
            .HasPrincipalKey((Contact contact) => new { contact.TenantId, contact.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
