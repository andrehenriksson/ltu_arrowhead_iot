# Dockerfile for Irrigation Controller Service
# Build context: smart-greenhouse folder

FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project files
COPY ["SmartGreenhouse.slnx", "."]
COPY ["Greenhouse.Common/Greenhouse.Common.csproj", "Greenhouse.Common/"]
COPY ["Arrowhead.Client/Arrowhead.Client.csproj", "Arrowhead.Client/"]
COPY ["Arrowhead.Provider/Arrowhead.Provider.csproj", "Arrowhead.Provider/"]
COPY ["irrigation-controller/irrigation-controller.csproj", "irrigation-controller/"]

# Restore dependencies
RUN dotnet restore "irrigation-controller/irrigation-controller.csproj"

# Copy source code
COPY Greenhouse.Common/ Greenhouse.Common/
COPY Arrowhead.Client/ Arrowhead.Client/
COPY Arrowhead.Provider/ Arrowhead.Provider/
COPY irrigation-controller/ irrigation-controller/

# Build the application
WORKDIR /src/irrigation-controller
RUN dotnet build -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app

# Copy published application
COPY --from=publish /app/publish .

# Set environment variables
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Entry point
ENTRYPOINT ["dotnet", "irrigation-controller.dll"]
