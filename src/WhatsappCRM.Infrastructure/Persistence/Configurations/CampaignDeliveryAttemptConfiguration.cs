using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Campaigns;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class CampaignDeliveryAttemptConfiguration : IEntityTypeConfiguration<CampaignDeliveryAttempt>
{
    public void Configure(EntityTypeBuilder<CampaignDeliveryAttempt> builder)
    {
        builder.ToTable("CampaignDeliveryAttempts", "broadcasting");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Status).HasMaxLength(32).IsRequired();
        builder.Property(a => a.MetaMessageId).HasMaxLength(128);
        builder.Property(a => a.ErrorCode).HasMaxLength(64);
        builder.Property(a => a.ErrorTitle).HasMaxLength(512);
        builder.Property(a => a.ErrorDetails).HasMaxLength(2048);
        builder.HasIndex(a => new { a.TenantId, a.CampaignRecipientId, a.AttemptNumber }).IsUnique();
        builder.HasIndex(a => new { a.TenantId, a.MetaMessageId });
        builder.HasOne<CampaignRecipient>().WithMany().HasForeignKey(a => a.CampaignRecipientId).OnDelete(DeleteBehavior.Cascade);
    }
}
