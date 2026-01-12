using './main.bicep'

param environment = 'dev'
param location = 'westeurope'
param baseName = 'eventhub'
param sqlAdminLogin = 'sqladmin'
// sqlAdminPassword should be provided via command line or Key Vault
