using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Broadcasting.InboundMessages;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class OutboundInboxMessageConfiguration : IEntityTypeConfiguration<OutboundInboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboundInboxMessage> builder)
    {
        builder.ToTable("OutboundInboxMessages", "broadcasting");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.MetaMessageId)
            .HasMaxLength(128);

        builder.Property(message => message.TextBody)
            .HasMaxLength(4096)
            .IsRequired();

        builder.HasIndex(message => new { message.TenantId, message.ContactId, message.SentAt });

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(message => message.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Contact>()
            .WithMany()
            .HasForeignKey(message => new { message.TenantId, message.ContactId })
            .HasPrincipalKey(contact => new { contact.TenantId, contact.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
