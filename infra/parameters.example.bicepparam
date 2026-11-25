using './main.bicep'

param location = 'REPLACE_WITH_AZURE_REGION'
param principalObjectId = 'REPLACE_WITH_DEVELOPER_OBJECT_ID'
param providerSelection = 'AzureOpenAI'

param azureOpenAIName = 'REPLACE_WITH_GLOBALLY_UNIQUE_NAME'
param azureOpenAIDeploymentName = 'REPLACE_WITH_DEPLOYMENT_NAME'
param azureOpenAIModelFormat = 'OpenAI'
param azureOpenAIModelName = 'REPLACE_WITH_AVAILABLE_MODEL_NAME'
param azureOpenAIModelVersion = 'REPLACE_WITH_AVAILABLE_MODEL_VERSION'
param azureOpenAIDeploymentSku = 'REPLACE_WITH_AVAILABLE_SKU'
param azureOpenAIDeploymentCapacity = 1

param foundryName = 'REPLACE_WITH_GLOBALLY_UNIQUE_NAME'
param foundryProjectName = 'REPLACE_WITH_PROJECT_NAME'
param foundryDeploymentName = 'REPLACE_WITH_DEPLOYMENT_NAME'
param foundryModelFormat = 'REPLACE_WITH_MODEL_FORMAT'
param foundryModelName = 'REPLACE_WITH_AVAILABLE_MODEL_NAME'
param foundryModelVersion = 'REPLACE_WITH_AVAILABLE_MODEL_VERSION'
param foundryDeploymentSku = 'REPLACE_WITH_AVAILABLE_SKU'
param foundryDeploymentCapacity = 1
