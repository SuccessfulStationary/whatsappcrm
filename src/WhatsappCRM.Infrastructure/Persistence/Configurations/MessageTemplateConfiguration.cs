using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Persistence.Configurations;

internal sealed class MessageTemplateConfiguration : IEntityTypeConfiguration<MessageTemplate>
{
    public void Configure(EntityTypeBuilder<MessageTemplate> builder)
    {
        builder.ToTable("MessageTemplates", "broadcasting");

        builder.HasKey(template => template.Id);
        builder.HasAlternateKey(template => new { template.TenantId, template.Id });

        builder.Property(template => template.MetaTemplateName)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(template => template.LanguageCode)
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(template => template.Category)
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(template => template.VariableSchemaJson)
            .IsRequired();

        builder.Property(template => template.MetaTemplateId).HasMaxLength(128).IsRequired();
        builder.Property(template => template.ApprovalStatus).HasMaxLength(32).IsRequired();
        builder.Property(template => template.ComponentsJson).IsRequired();

        builder.HasIndex(template => new
            {
                template.TenantId,
                template.MetaTemplateName,
                template.LanguageCode
            })
            .IsUnique();

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(template => template.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
