using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Broadcasting.InboundMessages;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class InboundMessageConfiguration : IEntityTypeConfiguration<InboundMessage>
{
    public void Configure(EntityTypeBuilder<InboundMessage> builder)
    {
        builder.ToTable("InboundMessages", "broadcasting");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.MetaMessageId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(message => message.FromPhone)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(message => message.Type)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(message => message.TextBody)
            .HasMaxLength(4096);

        builder.Property(message => message.PayloadJson)
            .IsRequired();

        builder.HasIndex(message => new { message.TenantId, message.MetaMessageId })
            .IsUnique();

        builder.HasIndex(message => new
        {
            message.TenantId,
            message.ContactId,
            message.ReceivedAt
        });

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(message => message.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(message => message.Contact)
            .WithMany()
            .HasForeignKey(message => new { message.TenantId, message.ContactId })
            .HasPrincipalKey((Contact contact) => new { contact.TenantId, contact.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
