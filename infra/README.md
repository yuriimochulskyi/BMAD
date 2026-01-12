# Event Hub Infrastructure

Azure infrastructure defined as code using Bicep.

## Resources Created

| Resource | Description |
|----------|-------------|
| App Service Plan | Hosts API and Functions (B1 tier) |
| App Service | .NET 8 Web API |
| Azure Functions | Service Bus event processor |
| SQL Server + Database | Event storage (Basic tier) |
| Service Bus | Message queue for events |
| Application Insights | Monitoring and logging |
| Log Analytics | Log storage |
| Static Web App | Angular frontend hosting |
| Storage Account | Functions runtime storage |

## Prerequisites

- Azure CLI installed
- Azure subscription
- Contributor access to subscription

## Deployment

### 1. Login to Azure

```bash
az login
az account set --subscription "<your-subscription-id>"
```

### 2. Create Resource Group

```bash
az group create --name rg-eventhub-dev --location westeurope
```

### 3. Deploy Infrastructure

```bash
cd infra

# Deploy with password prompt
az deployment group create \
  --resource-group rg-eventhub-dev \
  --template-file main.bicep \
  --parameters main.bicepparam \
  --parameters sqlAdminPassword='<your-secure-password>'
```

### 4. Get Outputs

```bash
az deployment group show \
  --resource-group rg-eventhub-dev \
  --name main \
  --query properties.outputs
```

## Environments

| Environment | Resource Group | Purpose |
|-------------|---------------|---------|
| dev | rg-eventhub-dev | Development/testing |
| staging | rg-eventhub-staging | Pre-production |
| prod | rg-eventhub-prod | Production |

## Cost Estimation (Dev Environment)

| Resource | SKU | Est. Monthly Cost |
|----------|-----|-------------------|
| App Service Plan | B1 | ~$13 |
| SQL Database | Basic | ~$5 |
| Service Bus | Basic | ~$0.05/million ops |
| Application Insights | Pay-as-you-go | ~$2-5 |
| Static Web App | Free | $0 |
| Storage | Standard LRS | ~$1 |
| **Total** | | **~$25-30/month** |

## Clean Up

```bash
az group delete --name rg-eventhub-dev --yes --no-wait
```
