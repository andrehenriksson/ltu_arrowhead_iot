# Dockerfile for Greenhouse Dashboard (Blazor Server)
# Build context: smart-greenhouse folder

FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project files
COPY ["SmartGreenhouse.slnx", "."]
COPY ["Greenhouse.Common/Greenhouse.Common.csproj", "Greenhouse.Common/"]
COPY ["greenhouse-dashboard/greenhouse-dashboard.csproj", "greenhouse-dashboard/"]

# Restore dependencies
RUN dotnet restore "greenhouse-dashboard/greenhouse-dashboard.csproj"

# Copy source code
COPY Greenhouse.Common/ Greenhouse.Common/
COPY greenhouse-dashboard/ greenhouse-dashboard/

# Build the application
WORKDIR /src/greenhouse-dashboard
RUN dotnet build -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app

# Copy published application
COPY --from=publish /app/publish .

# Set environment variables for Blazor Server
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

# Expose port
EXPOSE 8080

# Health check for Blazor Server app
HEALTHCHECK --interval=30s --timeout=10s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Entry point
ENTRYPOINT ["dotnet", "greenhouse-dashboard.dll"]
