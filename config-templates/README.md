# Arrowhead Core Services Configuration Templates

This directory contains configuration template files for the three Arrowhead Core Services, with separate templates for each authentication mode.

## How It Works

The script updates the `application.properties` files for each core service and restarts the Docker containers.

## Directory Contents

### Template Files

| File | Description |
|------|-------------|
| `serviceregistry-declared.properties` | ServiceRegistry - Declared auth |
| `serviceregistry-certificate.properties` | ServiceRegistry - Certificate auth |
| `consumerauthorization-declared.properties` | ConsumerAuthorization - Declared auth |
| `consumerauthorization-certificate.properties` | ConsumerAuthorization - Certificate auth |
| `dynamicserviceorchestration-declared.properties` | DynamicServiceOrchestration - Declared auth |
| `dynamicserviceorchestration-certificate.properties` | DynamicServiceOrchestration - Certificate auth |

### Scripts

| File | Description |
|------|-------------|
| `Switch-AuthenticationMode.ps1` | PowerShell script to switch authentication mode |

## Authentication Modes

### Declared Authentication
- Uses information in request header to authenticate itself: Authorization: Bearer SYSTEM//<system-name>
- Client certificates are optional
- `server.ssl.client-auth=none`
- `server.ssl.enabled=false`
- `authentication.policy=declared`

### Certificate Authentication
- Uses X.509 certificates for system authentication
- Client certificates are required
- `server.ssl.client-auth=need`
- `server.ssl.enabled=true`
- `authentication.policy=certificate`

## Usage

### Running the Switch Script

1. Open PowerShell in the `config-templates` directory
2. Run the script:
   ```powershell
   .\Switch-AuthenticationMode.ps1
   ```
3. Select the desired option from the menu
4. Confirm the operation when prompted

### Script Options

- `-Force`: Skip confirmation prompt
  ```powershell
  .\Switch-AuthenticationMode.ps1 -Force
  ```

### Menu Options

| Option | Description |
|--------|-------------|
| **[1] Declared Authentication** | Switch to username/password authentication (development) |
| **[2] Certificate Authentication** | Switch to X.509 certificate authentication (production) |
| **[3] Check Current Status** | Display current authentication mode in containers and host files |
| **[4] Clean Up Backup Files** | Delete all `application.properties.backup.*` files |
| **[Q] Quit** | Exit the script |

### What the Script Does (Options 1 & 2)

When switching authentication mode, the script performs these steps in order:

1. **Stop Docker containers** - Runs `docker-compose down` to stop all running containers
2. **Backup existing config files** - Creates timestamped backups (e.g., `application.properties.backup.20260202-143000`)
3. **Copy template files** - Copies the appropriate template to each service's config directory
4. **Verify file copy** - Confirms the correct `authentication.policy` setting was written
5. **Start Docker containers** - Runs `docker-compose up -d` to start containers with new config
6. **Verify container config** - Checks that each container is using the expected authentication mode
7. **Display summary** - Shows the results and any issues

### Check Current Status (Option 3)

Displays the authentication mode in:
- **Running containers** - What the containers are actually using right now
- **Host config files** - What's saved on disk (what containers will use after restart)

If these don't match, containers need to be restarted.

### Clean Up Backup Files (Option 4)

Scans all service config directories for backup files and offers to delete them.

## Prerequisites

- Docker Desktop must be running
- Use `compose-default.yaml` as your `compose.yaml` (it reads from properties files)
- PowerShell 5.1 or later

## Files Updated by the Script

- `ServiceRegistry/config/application.properties`
- `ConsumerAuthorization/config/application.properties`  
- `DynamicServiceOrchestration/config/application.properties`

## Service URLs

After switching authentication mode, the services will be available at:

| Service | URL |
|---------|-----|
| ServiceRegistry | https://localhost:8443 |
| DynamicServiceOrchestration | https://localhost:8441 |
| ConsumerAuthorization | https://localhost:8445 |

## Backup Files

When the script updates configuration files, it automatically creates timestamped backups:
```
application.properties.backup.20260202-143000
```

You can restore a previous configuration by renaming the backup file back to the original name.

## Key Configuration Differences

### Application Properties

| Setting | Declared Mode | Certificate Mode |
|---------|---------------|------------------|
| `authentication.policy` | `declared` | `certificate` |
| `server.ssl.client-auth` | `none` | `need` |

## Important: compose-default.yaml

Make sure your `compose.yaml` is based on `compose-default.yaml`, which does NOT hardcode the authentication environment variables. This allows the `application.properties` settings to take effect.

If your `compose.yaml` contains hardcoded `AUTHENTICATION_POLICY` environment variables, those will override the properties files and the script won't work correctly.

## Important: Preventing Config Overwrites on Container Restart

The Arrowhead Docker images contain an entrypoint script that copies default configuration from `/app/config_temp` to `/app/config` on every container start. This can **overwrite your custom configuration** when containers restart.

### The Problem

The entrypoint script in each Arrowhead image does:
```sh
if [ -d "/app/config_temp" ] && [ "$(ls -A /app/config_temp)" ]; then
    cp -r /app/config_temp/* /app/config/    # Overwrites your config!
    rm -rf /app/config_temp
fi
```

### The Solution

Add a `tmpfs` mount for `/app/config_temp` in your `compose.yaml` for each core service. This creates an empty in-memory filesystem, making the entrypoint skip the copy operation.

```yaml
serviceregistry:
    image: aitiaiiot/arrowhead-serviceregistry:5.2.0
    # ... other settings ...
    volumes:
        - ${CLOUD_DIR}/ServiceRegistry/config:/app/config
    tmpfs:
        - /app/config_temp  # Prevents entrypoint from overwriting config
```

Apply this to all three core services:
- `serviceregistry`
- `serviceorchestration-dynamic`
- `consumerauthorization`

### Symptoms of Missing tmpfs Mount

If you notice that:
- Config files are correctly updated by the script
- But containers show the old configuration after restart
- The script's verification step fails

Then check that your `compose.yaml` has the `tmpfs` mount for `/app/config_temp`.
