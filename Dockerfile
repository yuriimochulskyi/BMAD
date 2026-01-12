# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY backend/EventHub.Core/EventHub.Core.csproj EventHub.Core/
COPY backend/EventHub.Data/EventHub.Data.csproj EventHub.Data/
COPY backend/EventHub.API/EventHub.API.csproj EventHub.API/
RUN dotnet restore EventHub.API/EventHub.API.csproj

# Copy everything and build
COPY backend/ .
RUN dotnet publish EventHub.API/EventHub.API.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Create non-root user for security
RUN adduser --disabled-password --gecos '' appuser
USER appuser

COPY --from=build /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "EventHub.API.dll"]
