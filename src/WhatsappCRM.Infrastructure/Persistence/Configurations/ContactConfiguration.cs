using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.ToTable("Contacts", "broadcasting");

        builder.HasKey(contact => contact.Id);
        builder.HasAlternateKey(contact => new { contact.TenantId, contact.Id });

        builder.Property(contact => contact.Phone)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(contact => contact.OptInStatus)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(contact => contact.Source)
            .HasMaxLength(128);

        builder.Property(contact => contact.OptOutSource)
            .HasMaxLength(128);

        builder.Property(contact => contact.TagsJson)
            .IsRequired();

        builder.HasIndex(contact => new { contact.TenantId, contact.Phone })
            .IsUnique();

        builder.HasIndex(contact => new { contact.TenantId, contact.LastInboundAt });

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(contact => contact.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
