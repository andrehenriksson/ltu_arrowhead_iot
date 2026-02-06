# Arrowhead Management Portal

A modern web-based management portal for Arrowhead Framework 5.2 Local Cloud built with ASP.NET Core Blazor and MudBlazor.

## Features

- 📊 **Dashboard**: Real-time overview of your Arrowhead Local Cloud health and statistics
- 🖥️ **Systems Management**: View, add, and manage systems in the Service Registry
- 🔧 **Services Management**: Browse and inspect registered services with their interfaces
- 📱 **Devices Management**: Manage devices and their metadata
- 🔐 **Authorization Policies**: Grant and revoke consumer authorization policies
- 🔄 **Orchestration**: View push subscriptions, history, and service locks
- ⚙️ **Settings**: Configure connection settings and view diagnostics

## Technology Stack

- **Framework**: .NET 8.0 / ASP.NET Core Blazor Server
- **UI Library**: MudBlazor (Material Design 3)
- **Target**: Arrowhead Framework 5.2
- **Architecture**: Clean Architecture with separate Client, Core, and Web layers

## Prerequisites

- .NET 8.0 SDK or later
- Running Arrowhead Framework 5.2 Core Systems:
  - Service Registry (default: https://localhost:8443)
  - Consumer Authorization (default: https://localhost:8445)
  - Dynamic Orchestration (default: https://localhost:8446)

## Quick Start

1. **Clone and navigate to the project**:
   ```powershell
   cd ArrowheadPortal
   ```

2. **Configure the connection** (optional):
   Edit `src/ArrowheadPortal.Web/appsettings.json` to point to your Arrowhead services:
   ```json
   {
     "Arrowhead": {
       "ValidateCertificates": false,
       "ServiceRegistry": {
         "BaseUrl": "https://localhost:8443/serviceregistry"
       },
       "ConsumerAuthorization": {
         "BaseUrl": "https://localhost:8445/consumerauthorization"
       },
       "DynamicOrchestration": {
         "BaseUrl": "https://localhost:8446/serviceorchestration"
       }
     }
   }
   ```

3. **Build and run**:
   ```powershell
   dotnet run --project src/ArrowheadPortal.Web
   ```

4. **Open your browser** and navigate to `https://localhost:5001` or `http://localhost:5000`

## Project Structure

```
ArrowheadPortal/
├── src/
│   ├── ArrowheadPortal.Client/     # Arrowhead API client SDK
│   │   ├── Clients/                # HTTP clients for each core system
│   │   ├── Models/                 # DTOs matching AH5.2 API
│   │   └── Configuration/          # Client configuration
│   ├── ArrowheadPortal.Core/       # Business logic and services
│   │   ├── Models/                 # Domain models
│   │   └── Services/               # Application services
│   └── ArrowheadPortal.Web/        # Blazor Server web application
│       └── Components/
│           ├── Layout/             # Main layout with navigation
│           └── Pages/              # Blazor pages
└── ArrowheadPortal.sln
```

## Configuration

### SSL/TLS Certificates

For production use with certificate authentication:

```json
{
  "Arrowhead": {
    "ValidateCertificates": true,
    "ClientCertificatePath": "/path/to/client.p12",
    "ClientCertificatePassword": "your-password"
  }
}
```

### Environment Variables

You can override configuration using environment variables:

- `Arrowhead__ServiceRegistry__BaseUrl`
- `Arrowhead__ConsumerAuthorization__BaseUrl`
- `Arrowhead__DynamicOrchestration__BaseUrl`
- `Arrowhead__ValidateCertificates`

## Docker Deployment

Build and run using Docker:

```bash
docker build -t arrowhead-portal .
docker run -p 5000:8080 arrowhead-portal
```

Or using Docker Compose with the Arrowhead core systems:

```bash
docker-compose up -d
```

## Arrowhead 5.2 API Compatibility

This portal is built specifically for **Arrowhead Framework 5.2** and uses the following API endpoints:

| Core System | Base Path | Port |
|-------------|-----------|------|
| Service Registry | `/serviceregistry` | 8443 |
| Consumer Authorization | `/consumerauthorization` | 8445 |
| Dynamic Orchestration | `/serviceorchestration` | 8446 |

### Supported Operations

#### Service Registry
- `GET /system` - Query systems
- `POST /system` - Register system
- `DELETE /system/{id}` - Unregister system
- `GET /device` - Query devices
- `POST /device` - Register device
- `DELETE /device/{id}` - Unregister device
- `GET /service` - Query services
- `POST /service` - Register service
- `DELETE /service/{id}` - Unregister service

#### Consumer Authorization
- `GET /policy` - Query policies
- `POST /policy` - Grant policies
- `DELETE /policy` - Revoke policies

#### Dynamic Orchestration
- `GET /subscription` - Query subscriptions
- `DELETE /subscription` - Unsubscribe
- `GET /history` - Query orchestration history
- `GET /lock` - Query service locks
- `DELETE /lock` - Remove locks

## Development

### Building

```powershell
dotnet build
```

### Running in Development

```powershell
dotnet run --project src/ArrowheadPortal.Web --environment Development
```

### Hot Reload

The project supports hot reload for rapid development:

```powershell
dotnet watch --project src/ArrowheadPortal.Web
```

## Screenshots

The portal features a modern Material Design interface with:
- Dark/Light mode toggle
- Responsive sidebar navigation
- Data grids with search and pagination
- Modal dialogs for CRUD operations
- Real-time health indicators

## License

This project is provided for educational and demonstration purposes.

## Contributing

Contributions are welcome! Please feel free to submit pull requests.

## Acknowledgments

- [Arrowhead Framework](https://github.com/eclipse-arrowhead) - Eclipse Arrowhead Project
- [MudBlazor](https://mudblazor.com/) - Material Design Component Framework
- [ASP.NET Core Blazor](https://docs.microsoft.com/aspnet/core/blazor/) - Microsoft Blazor Framework
