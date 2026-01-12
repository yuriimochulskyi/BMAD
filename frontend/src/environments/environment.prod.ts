export const environment = {
  production: true,
  // In Azure, frontend is served from Static Web App
  // API calls are proxied via staticwebapp.config.json or use full URL
  apiUrl: 'https://YOUR_APP_SERVICE_NAME.azurewebsites.net/api',
  hubUrl: 'https://YOUR_APP_SERVICE_NAME.azurewebsites.net/event-hub',
  retryAttempts: 3,
  retryDelay: 1000
};

// NOTE: Replace YOUR_APP_SERVICE_NAME with actual Azure App Service name after deployment
