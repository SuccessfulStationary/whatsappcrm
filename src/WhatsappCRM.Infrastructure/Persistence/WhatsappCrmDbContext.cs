using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Persistence.Configurations;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Broadcasting.InboundMessages;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.Modules.Authentication;
using WhatsappCRM.Modules.Tenants;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Persistence;

public sealed class WhatsappCrmDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public WhatsappCrmDbContext(DbContextOptions<WhatsappCrmDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public Guid CurrentTenantId => _tenantContext.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<AuthUser> AuthUsers => Set<AuthUser>();

    public DbSet<Contact> Contacts => Set<Contact>();

    public DbSet<MessageTemplate> MessageTemplates => Set<MessageTemplate>();

    public DbSet<TenantAutoReplySettings> TenantAutoReplySettings => Set<TenantAutoReplySettings>();

    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<CampaignRecipient> CampaignRecipients => Set<CampaignRecipient>();

    public DbSet<CampaignDeliveryAttempt> CampaignDeliveryAttempts => Set<CampaignDeliveryAttempt>();

    public DbSet<InboundMessage> InboundMessages => Set<InboundMessage>();

    public DbSet<OutboundInboxMessage> OutboundInboxMessages => Set<OutboundInboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        modelBuilder.ApplyConfiguration(new AuthUserConfiguration());
        modelBuilder.ApplyConfiguration(new ContactConfiguration());
        modelBuilder.ApplyConfiguration(new MessageTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new TenantAutoReplySettingsConfiguration());
        modelBuilder.ApplyConfiguration(new CampaignConfiguration());
        modelBuilder.ApplyConfiguration(new CampaignRecipientConfiguration());
        modelBuilder.ApplyConfiguration(new CampaignDeliveryAttemptConfiguration());
        modelBuilder.ApplyConfiguration(new InboundMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboundInboxMessageConfiguration());

        modelBuilder.Entity<Contact>().HasQueryFilter(contact => contact.TenantId == CurrentTenantId);
        modelBuilder.Entity<MessageTemplate>().HasQueryFilter(template => template.TenantId == CurrentTenantId);
        modelBuilder.Entity<TenantAutoReplySettings>().HasQueryFilter(settings => settings.TenantId == CurrentTenantId);
        modelBuilder.Entity<Campaign>().HasQueryFilter(campaign => campaign.TenantId == CurrentTenantId);
        modelBuilder.Entity<CampaignRecipient>().HasQueryFilter(recipient => recipient.TenantId == CurrentTenantId);
        modelBuilder.Entity<CampaignDeliveryAttempt>().HasQueryFilter(attempt => attempt.TenantId == CurrentTenantId);
        modelBuilder.Entity<InboundMessage>().HasQueryFilter(message => message.TenantId == CurrentTenantId);
        modelBuilder.Entity<OutboundInboxMessage>().HasQueryFilter(message => message.TenantId == CurrentTenantId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenantScope();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnforceTenantScope();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceTenantScope()
    {
        var tenantId = CurrentTenantId;
        if (tenantId == Guid.Empty)
        {
            return;
        }

        foreach (var entry in ChangeTracker.Entries<ITenantScoped>())
        {
            if (entry.State is EntityState.Detached or EntityState.Unchanged)
            {
                continue;
            }

            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty)
            {
                entry.Entity.TenantId = tenantId;
            }

            if (entry.Entity.TenantId != tenantId)
            {
                throw new InvalidOperationException("Tenant-scoped changes must match the active tenant.");
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(ITenantScoped.TenantId)).IsModified = false;
            }
        }
    }
}
