# Docker Deployment Guide for Smart Greenhouse

This guide explains how to deploy the Smart Greenhouse system using Docker Compose with support for both **Development** and **Production** configurations.

## 📁 Docker Files Overview

| File | Purpose |
|------|---------|
| `compose.yaml` | Base configuration with service definitions |
| `compose.override.yaml` | Development overrides (loaded automatically) |
| `compose.production.yaml` | Production configuration with SSL/certificates |
| `.env.example` | Template for environment variables |

## 🚀 Quick Start

### Development Mode (Default)

```bash
# Copy and configure environment variables
cp .env.example .env

# Start all services in development mode
docker compose up --build

# Or run in detached mode
docker compose up --build -d

# View logs
docker compose logs -f
```

### Production Mode

```bash
# Start with production configuration
docker compose -f compose.yaml -f compose.production.yaml up --build -d

# Or use the PowerShell script
./Start-SmartGreenhouse.ps1 -Mode Production -Docker
```

## 🔧 Configuration Modes

### Development Mode Features
- **No SSL/TLS**: Plain HTTP connections
- **Declared Authentication**: Bearer token-based (easier testing)
- **Host Networking**: Services accessible on localhost
- **Volume Mounts**: Source code mounted for hot-reload

### Production Mode Features
- **SSL/TLS Enabled**: HTTPS with X.509 certificates
- **Certificate Authentication**: mTLS for Arrowhead Framework
- **Isolated Networking**: Internal Docker network
- **Optimized Images**: No development tools

## 📊 Service Ports

| Service | Port | Description |
|---------|------|-------------|
| greenhouse-sensors | 8301 | Sensor data provider |
| weather-station | 8302 | External weather data |
| climate-controller | 8401 | Climate management |
| irrigation-controller | 8501 | Irrigation scheduling |
| greenhouse-actuators | 8502 | Actuator commands |
| greenhouse-dashboard | 5200 | Web monitoring UI |

## 🌐 Arrowhead Core Services

The compose files expect Arrowhead core services to be accessible:

| Service | Development Port | Production Port |
|---------|-----------------|-----------------|
| Service Registry | 8443 | 8443 |
| Orchestrator | 8441 | 8441 |
| Authorization | 8445 | 8445 |

### Option A: External Arrowhead Core
If running Arrowhead core separately (from parent folder):
```bash
cd ..
docker compose up -d
```

### Option B: Integrated Deployment
Uncomment the Arrowhead core services in `compose.yaml` to run everything together.

## 🔐 Certificate Setup (Production)

For production mode, certificates must be configured:

1. **Generate certificates** using the ArrowheadCertificateGenerator:
   ```bash
   cd ../ArrowheadCertificateGenerator
   dotnet run -- -systems "greenhouse-sensors,weather-station,climate-controller,irrigation-controller,greenhouse-actuators,greenhouse-dashboard" -output ../smart-greenhouse/certs
   ```

2. **Configure certificate paths** in `.env`:
   ```env
   CERT_PATH=./certs
   CERT_PASSWORD=your_secure_password
   ```

3. **Mount certificates** in compose.production.yaml volumes.

## 📝 Environment Variables

Copy `.env.example` to `.env` and customize:

```env
# Environment: Development or Production
ENVIRONMENT=Development

# Spring profile: default (no SSL) or secure (SSL)
SPRING_PROFILE=default

# Certificate password
CERT_PASSWORD=123456
```

## 🩺 Health Checks

All services include health check endpoints:

```bash
# Check individual service health
curl http://localhost:8301/health  # greenhouse-sensors
curl http://localhost:5200/health  # dashboard

# Check all services via Docker
docker compose ps
```

## 📋 Common Commands

```bash
# Build all images
docker compose build

# Start specific service
docker compose up greenhouse-sensors

# View logs for specific service
docker compose logs -f greenhouse-sensors

# Scale service (if supported)
docker compose up --scale greenhouse-sensors=2

# Stop all services
docker compose down

# Stop and remove volumes
docker compose down -v

# Rebuild single service
docker compose build greenhouse-sensors
docker compose up -d greenhouse-sensors
```

## 🐛 Troubleshooting

### Service Won't Start
```bash
# Check container logs
docker compose logs greenhouse-sensors

# Check if ports are available
netstat -an | findstr "8301"
```

### Certificate Errors (Production)
```bash
# Verify certificate files exist
ls -la certs/

# Check certificate validity
openssl x509 -in certs/greenhouse-sensors.crt -noout -dates
```

### Arrowhead Connection Failed
```bash
# Verify core services are running
curl http://localhost:8443/serviceregistry/echo

# Check network connectivity
docker compose exec greenhouse-sensors ping serviceregistry
```

## 🏗️ Building Individual Images

```bash
# Build from project directory
cd greenhouse-sensors
docker build -t smart-greenhouse/greenhouse-sensors:latest ../ -f Dockerfile

# Build with build args
docker build --build-arg CONFIGURATION=Release -t smart-greenhouse/greenhouse-sensors:v1.0 ../
```

## 📚 Related Documentation

- [Smart Greenhouse Documentation](docs/README.md)
- [Arrowhead Framework 5.x](https://arrowhead.2mps.eu/)
- [Arrowhead Documentation](../docs/README.md)
