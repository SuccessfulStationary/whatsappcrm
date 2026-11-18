# WhatsappCRM

Modular monolith for a multi-tenant WhatsApp broadcast system.

## Structure

- `src/WhatsappCRM.Api` - API composition root, tenant context from `X-Tenant-Id`.
- `src/WhatsappCRM.Infrastructure` - EF Core `DbContext`, mappings, migrations, provider selection.
- `src/Modules/Tenants` - tenant aggregate with WABA and Meta phone-number identifiers.
- `src/Modules/Broadcasting` - contacts, message templates, campaigns, and campaign recipients.
- `src/Shared/WhatsappCRM.SharedKernel` - shared tenant abstractions.

## Database

The default provider is SQL Server. Set `Database:Provider` to `PostgreSQL` to use Npgsql.

```powershell
dotnet ef database update `
  --project src/WhatsappCRM.Infrastructure `
  --startup-project src/WhatsappCRM.Api
```

```powershell
dotnet ef database update `
  --project src/WhatsappCRM.Infrastructure `
  --startup-project src/WhatsappCRM.Api `
  -- --provider PostgreSQL
```

Design-time provider and connection string can also be overridden with:

- `WHATSAPPCRM_DATABASE_PROVIDER`
- `WHATSAPPCRM_CONNECTION_STRING`

The initial migration is provider-neutral EF Core migration code and avoids SQL Server-only or PostgreSQL-only column types.

## WhatsApp tenant configuration

Runtime code binds `WhatsApp` to strongly typed options. Tenant-specific values are keyed by `TenantId`:

```json
{
  "WhatsApp": {
    "GraphApiBaseUrl": "https://graph.facebook.com",
    "Tenants": {
      "11111111-1111-1111-1111-111111111111": {
        "PhoneNumberId": "1234567890",
        "WabaId": "9876543210",
        "GraphApiVersion": "23.0"
      }
    }
  }
}
```

Development secrets are loaded from user-secrets:

```powershell
dotnet user-secrets --project src/WhatsappCRM.Api set "WhatsApp:Tenants:11111111-1111-1111-1111-111111111111:PermanentAccessToken" "<token>"
dotnet user-secrets --project src/WhatsappCRM.Api set "WhatsApp:Tenants:11111111-1111-1111-1111-111111111111:WebhookVerifyToken" "<verify-token>"
```

Production loads secrets from Azure Key Vault when `ASPNETCORE_ENVIRONMENT=Production`. Set `WhatsApp:KeyVault:VaultUri`, for example with `WhatsApp__KeyVault__VaultUri`, and create Key Vault secrets using the configuration provider separator:

```text
WhatsApp--Tenants--11111111-1111-1111-1111-111111111111--PermanentAccessToken
WhatsApp--Tenants--11111111-1111-1111-1111-111111111111--WebhookVerifyToken
```

`IWhatsAppApiClient` is registered as a typed `HttpClient`. For a tenant configured with `GraphApiVersion` `23.0`, the client base address is `https://graph.facebook.com/v23.0/`.

## Admin tenant onboarding

Phase 1-3 manual onboarding uses the internal admin endpoint:

```http
POST /api/admin/tenants
Content-Type: application/json

{
  "wabaId": "9876543210",
  "phoneNumberId": "1234567890",
  "permanentAccessToken": "<token>",
  "webhookVerifyToken": "<optional-token>",
  "graphApiVersion": "25.0"
}
```

The endpoint creates the `Tenant` row and writes these Key Vault secrets so the existing `WhatsApp:Tenants:{TenantId}` options binding can resolve the tenant after the Key Vault configuration provider reloads:

```text
WhatsApp--Tenants--{TenantId}--WabaId
WhatsApp--Tenants--{TenantId}--PhoneNumberId
WhatsApp--Tenants--{TenantId}--PermanentAccessToken
WhatsApp--Tenants--{TenantId}--WebhookVerifyToken
WhatsApp--Tenants--{TenantId}--GraphApiVersion
```

If `webhookVerifyToken` is omitted, the endpoint generates one and returns it once in the response. Configure `AdminTenantOnboarding:KeyVaultConfigurationReloadMinutes` to control how quickly newly written secrets become available to options binding.

## Broadcast jobs

Campaign execution is registered as a Hangfire job through `IBroadcastCampaignJobScheduler`.

```csharp
backgroundJobScheduler.EnqueueRunCampaign(campaignId);
```

`IBroadcastCampaignService.RunCampaignAsync(Guid campaignId)` resolves the campaign tenant, filters opted-in contacts using `Campaign.SegmentFilterJson`, sends in batches, and stores each Meta message ID on `CampaignRecipient`.

Supported segment filter fields:

```json
{
  "source": "landing-page",
  "tagsAny": ["vip", "trial"],
  "tagsAll": ["opted-broadcast"],
  "phoneNumbers": ["15551234567"]
}
```

The `BroadcastCampaigns` configuration section controls batch size and delay between batches per messaging tier.

The cached tenant messaging tier is refreshed by the phone-number health Hangfire job. Campaign launch validation uses this cached value to reject campaigns that exceed the current tier.

## Contact consent API

Explicit opt-in:

```http
POST /api/tenants/{tenantId}/contacts/opt-in
Content-Type: application/json

{
  "phone": "+15551234567",
  "timestamp": "2026-09-04T12:00:00Z",
  "source": "landing-page"
}
```

Immediate opt-out:

```http
POST /api/tenants/{tenantId}/contacts/opt-out
Content-Type: application/json

{
  "phone": "+15551234567",
  "source": "unsubscribe-keyword"
}
```

Phone numbers are normalized to country-code digits. Existing opted-in contacts are rejected as duplicates; existing opted-out, pending, or inbound-created contacts can record fresh explicit consent.

## Inbox API

Active 24-hour customer-service windows:

```http
GET /api/tenants/{tenantId}/inbox
```

Free-form reply inside an active window:

```http
POST /api/tenants/{tenantId}/inbox/{contactId}/reply
Content-Type: application/json

{
  "message": "Thanks, our team will follow up shortly."
}
```

If the contact's latest inbound message is older than 24 hours, the reply endpoint returns a validation error telling the sender to use a template message.

## Campaign status API

Current aggregate delivery status:

```http
GET /api/tenants/{tenantId}/campaigns/{campaignId}/status
```

The response includes cumulative `sent`, `delivered`, `read`, and `failed` counts plus `pending` and `total`.

Live campaign recipient status updates are available through SignalR:

```text
/hubs/tenants/{tenantId}/campaign-status
```

After connecting, call `SubscribeToCampaign(campaignId)`. The hub sends an initial `CampaignStatusSnapshot` event, then webhook-driven recipient updates on `CampaignRecipientStatusChanged`.

## Phone number health

A recurring Hangfire job polls each configured tenant's Meta phone-number endpoint and stores the latest quality rating, raw messaging limit value, parsed messaging tier, last successful sync time, and last sync error on the `Tenant` record.

```json
{
  "PhoneNumberHealth": {
    "Enabled": true,
    "CronExpression": "0 * * * *",
    "StaleAfterMinutes": 360
  }
}
```

Dashboard status:

```http
GET /api/tenants/{tenantId}/whatsapp/phone-number/status?recipientCount=5000
```

When `recipientCount` is supplied, the response includes `wouldExceedCurrentTier` and a warning message if the planned campaign is larger than the cached tier allows.
