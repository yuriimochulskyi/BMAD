using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using EventHub.Data.DbContext;
using EventHub.Core.Interfaces;
using EventHub.Data.Repositories;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        // Add Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Configure database context
        var sqlConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString");
        services.AddDbContext<EventHubDbContext>(options =>
        {
            options.UseSqlServer(sqlConnectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });

        // Register repositories
        services.AddScoped<IEventRepository, EventRepository>();
    })
    .Build();

host.Run();
