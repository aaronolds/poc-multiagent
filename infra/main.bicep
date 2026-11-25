targetScope = 'resourceGroup'

@description('Azure region for the model resources.')
param location string

@description('Object ID of the existing developer user who will invoke the models.')
param principalObjectId string

@description('Select Azure OpenAI, Microsoft Foundry, or both.')
@allowed([
  'AzureOpenAI'
  'Foundry'
  'Both'
])
param providerSelection string

@description('Globally unique Azure OpenAI resource name.')
param azureOpenAIName string

@description('Azure OpenAI deployment name used by the application.')
param azureOpenAIDeploymentName string

@description('Azure OpenAI model format, name, and version selected from regional availability.')
param azureOpenAIModelFormat string
param azureOpenAIModelName string
param azureOpenAIModelVersion string

@description('Azure OpenAI deployment SKU and capacity.')
param azureOpenAIDeploymentSku string
@minValue(1)
param azureOpenAIDeploymentCapacity int

@description('Globally unique Microsoft Foundry resource name.')
param foundryName string

@description('Microsoft Foundry project name.')
param foundryProjectName string

@description('Foundry deployment name used by the application.')
param foundryDeploymentName string

@description('Foundry model format, name, and version selected from regional availability.')
param foundryModelFormat string
param foundryModelName string
param foundryModelVersion string

@description('Foundry deployment SKU and capacity.')
param foundryDeploymentSku string
@minValue(1)
param foundryDeploymentCapacity int

var useAzureOpenAI = providerSelection == 'AzureOpenAI' || providerSelection == 'Both'
var useFoundry = providerSelection == 'Foundry' || providerSelection == 'Both'
var azureOpenAIUserRoleId = '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'
var foundryUserRoleId = '53ca6127-db72-4b80-b1b0-d745d6d5456d'

resource azureOpenAI 'Microsoft.CognitiveServices/accounts@2025-06-01' = if (useAzureOpenAI) {
  name: azureOpenAIName
  location: location
  kind: 'OpenAI'
  sku: {
    name: 'S0'
  }
  properties: {
    customSubDomainName: azureOpenAIName
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
  }
}

resource azureOpenAIDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = if (useAzureOpenAI) {
  parent: azureOpenAI
  name: azureOpenAIDeploymentName
  sku: {
    name: azureOpenAIDeploymentSku
    capacity: azureOpenAIDeploymentCapacity
  }
  properties: {
    model: {
      format: azureOpenAIModelFormat
      name: azureOpenAIModelName
      version: azureOpenAIModelVersion
    }
  }
}

resource azureOpenAIUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (useAzureOpenAI) {
  name: guid(azureOpenAI.id, principalObjectId, azureOpenAIUserRoleId)
  scope: azureOpenAI
  properties: {
    principalId: principalObjectId
    principalType: 'User'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', azureOpenAIUserRoleId)
  }
}

resource foundry 'Microsoft.CognitiveServices/accounts@2025-06-01' = if (useFoundry) {
  name: foundryName
  location: location
  kind: 'AIServices'
  sku: {
    name: 'S0'
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    allowProjectManagement: true
    customSubDomainName: foundryName
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
  }
}

resource foundryProject 'Microsoft.CognitiveServices/accounts/projects@2025-06-01' = if (useFoundry) {
  parent: foundry
  name: foundryProjectName
  location: location
  properties: {
    description: 'Local multi-agent orchestrator POC'
    displayName: foundryProjectName
  }
}

resource foundryDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = if (useFoundry) {
  parent: foundry
  name: foundryDeploymentName
  sku: {
    name: foundryDeploymentSku
    capacity: foundryDeploymentCapacity
  }
  properties: {
    model: {
      format: foundryModelFormat
      name: foundryModelName
      version: foundryModelVersion
    }
  }
}

resource foundryUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (useFoundry) {
  name: guid(foundryProject.id, principalObjectId, foundryUserRoleId)
  scope: foundryProject
  properties: {
    principalId: principalObjectId
    principalType: 'User'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', foundryUserRoleId)
  }
}

output azureOpenAIEndpoint string = useAzureOpenAI ? azureOpenAI!.properties.endpoint : ''
output azureOpenAIDeployment string = useAzureOpenAI ? azureOpenAIDeployment.name : ''
output foundryProjectEndpoint string = useFoundry
  ? 'https://${foundryName}.services.ai.azure.com/api/projects/${foundryProjectName}'
  : ''
output foundryDeploymentOutput string = useFoundry ? foundryDeployment.name : ''
