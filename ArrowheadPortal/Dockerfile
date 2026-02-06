# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ArrowheadPortal.sln .
COPY src/ArrowheadPortal.Client/ArrowheadPortal.Client.csproj src/ArrowheadPortal.Client/
COPY src/ArrowheadPortal.Core/ArrowheadPortal.Core.csproj src/ArrowheadPortal.Core/
COPY src/ArrowheadPortal.Web/ArrowheadPortal.Web.csproj src/ArrowheadPortal.Web/

# Restore dependencies
RUN dotnet restore

# Copy source code
COPY . .

# Build
RUN dotnet build -c Release --no-restore

# Publish
RUN dotnet publish src/ArrowheadPortal.Web/ArrowheadPortal.Web.csproj -c Release -o /app/publish --no-build

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy published app
COPY --from=build /app/publish .

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/ || exit 1

# Entry point
ENTRYPOINT ["dotnet", "ArrowheadPortal.Web.dll"]
