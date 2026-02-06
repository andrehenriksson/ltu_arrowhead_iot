using System.Diagnostics;

namespace ArrowheadCertificateGenerator;

public class CertificateGenerator
{
    private bool _useOpenSsl;
    private bool _useKeytool;

    public CertificateGenerator()
    {
        _useOpenSsl = CertificateHelper.CheckOpenSslAvailable();
        _useKeytool = CertificateHelper.CheckKeytoolAvailable();

        if (!_useOpenSsl && !_useKeytool)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Warning: Neither OpenSSL nor keytool found in PATH.");
            Console.WriteLine("This tool will generate shell scripts instead of certificates.");
            Console.ResetColor();
        }
        else
        {
            Console.WriteLine($"Using: {(_useOpenSsl ? "OpenSSL" : "keytool")}");
        }
    }

    public async Task<bool> GenerateSignedCertificate(
        string caPath, string caPassword,
        string cn, bool isSystem,
        string outputPath, string certPassword)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"arrowhead_cert_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            string caKeyPath = Path.Combine(tempDir, "ca.key");
            string caCertPath = Path.Combine(tempDir, "ca.crt");
            string newKeyPath = Path.Combine(tempDir, "new.key");
            string newCsrPath = Path.Combine(tempDir, "new.csr");
            string newCertPath = Path.Combine(tempDir, "new.crt");

            // Extract CA key and cert from P12
            Console.WriteLine("  Extracting CA certificate...");
            if (!await RunCommand("openssl", 
                $"pkcs12 -in \"{caPath}\" -nocerts -nodes -out \"{caKeyPath}\" -passin pass:{caPassword}"))
            {
                return false;
            }

            if (!await RunCommand("openssl",
                $"pkcs12 -in \"{caPath}\" -nokeys -out \"{caCertPath}\" -passin pass:{caPassword}"))
            {
                return false;
            }

            // Generate new key
            Console.WriteLine("  Generating new key pair...");
            if (!await RunCommand("openssl", $"genrsa -out \"{newKeyPath}\" 2048"))
            {
                return false;
            }

            // Create CSR with proper subject
            Console.WriteLine("  Creating certificate signing request...");
            string subject;
            if (isSystem)
            {
                // SYSTEM type with DN Qualifier
                subject = $"/CN={cn}/dnQualifier=sy";
            }
            else
            {
                // OPERATOR type without DN Qualifier
                subject = $"/CN={cn}";
            }

            if (!await RunCommand("openssl",
                $"req -new -key \"{newKeyPath}\" -out \"{newCsrPath}\" -subj \"{subject}\""))
            {
                return false;
            }

            // Create SAN extension file
            string sanExtFile = Path.Combine(tempDir, "san_ext.cnf");
            string sanContent = GenerateSanExtensionContentForCn(cn, isSystem);
            await File.WriteAllTextAsync(sanExtFile, sanContent);

            // Sign with CA
            Console.WriteLine("  Signing with Cloud CA...");
            if (!await RunCommand("openssl",
                $"x509 -req -days 365 -in \"{newCsrPath}\" -CA \"{caCertPath}\" -CAkey \"{caKeyPath}\" " +
                $"-CAcreateserial -out \"{newCertPath}\" -extfile \"{sanExtFile}\""))
            {
                return false;
            }

            // Create P12
            Console.WriteLine("  Creating PKCS12 keystore...");
            string alias = cn;
            if (!await RunCommand("openssl",
                $"pkcs12 -export -in \"{newCertPath}\" -inkey \"{newKeyPath}\" " +
                $"-certfile \"{caCertPath}\" -out \"{outputPath}\" -name \"{alias}\" -passout pass:{certPassword}"))
            {
                return false;
            }

            return true;
        }
        finally
        {
            // Cleanup temp files
            try
            {
                Directory.Delete(tempDir, true);
            }
            catch { }
        }
    }

    public async Task<bool> GenerateFullChain(ChainConfig config)
    {
        string dir = config.OutputDirectory;
        string pw = config.Password;

        // Create scripts if no tools available
        if (!_useOpenSsl && !_useKeytool)
        {
            GenerateScripts(config);
            return true;
        }

        Console.WriteLine("\nGenerating certificate chain...\n");

        // Step 1: Master certificate (self-signed root)
        Console.WriteLine("Step 1: Creating Master certificate...");
        string masterKey = Path.Combine(dir, "master.key");
        string masterCert = Path.Combine(dir, "master.crt");
        string masterP12 = Path.Combine(dir, "master.p12");

        if (!await RunCommand("openssl", $"genrsa -out \"{masterKey}\" 4096")) return false;
        if (!await RunCommand("openssl",
            $"req -x509 -new -nodes -key \"{masterKey}\" -sha256 -days 3650 " +
            $"-out \"{masterCert}\" -subj \"/CN={config.MasterCN}\"")) return false;
        if (!await RunCommand("openssl",
            $"pkcs12 -export -in \"{masterCert}\" -inkey \"{masterKey}\" " +
            $"-out \"{masterP12}\" -name \"{config.MasterCN}\" -passout pass:{pw}")) return false;

        // Step 2: Organization certificate (signed by Master)
        Console.WriteLine("Step 2: Creating Organization certificate...");
        string orgKey = Path.Combine(dir, $"{config.OrganizationName}.key");
        string orgCsr = Path.Combine(dir, $"{config.OrganizationName}.csr");
        string orgCert = Path.Combine(dir, $"{config.OrganizationName}.crt");
        string orgP12 = Path.Combine(dir, $"{config.OrganizationName}.p12");

        if (!await RunCommand("openssl", $"genrsa -out \"{orgKey}\" 4096")) return false;
        if (!await RunCommand("openssl",
            $"req -new -key \"{orgKey}\" -out \"{orgCsr}\" -subj \"/CN={config.OrgCN}\"")) return false;
        
        // Create CA extensions file for Organization (can sign certificates)
        string orgExtFile = Path.Combine(dir, "org_ext.cnf");
        await File.WriteAllTextAsync(orgExtFile, 
            "basicConstraints=critical,CA:TRUE,pathlen:1\nkeyUsage=critical,keyCertSign,cRLSign");
        
        if (!await RunCommand("openssl",
            $"x509 -req -days 1825 -in \"{orgCsr}\" -CA \"{masterCert}\" -CAkey \"{masterKey}\" " +
            $"-CAcreateserial -out \"{orgCert}\" -extfile \"{orgExtFile}\"")) return false;
        if (!await RunCommand("openssl",
            $"pkcs12 -export -in \"{orgCert}\" -inkey \"{orgKey}\" -certfile \"{masterCert}\" " +
            $"-out \"{orgP12}\" -name \"{config.OrgCN}\" -passout pass:{pw}")) return false;

        // Step 3: Cloud certificate (signed by Organization)
        Console.WriteLine("Step 3: Creating Cloud certificate (CA)...");
        string cloudKey = Path.Combine(dir, $"{config.CloudName}.key");
        string cloudCsr = Path.Combine(dir, $"{config.CloudName}.csr");
        string cloudCert = Path.Combine(dir, $"{config.CloudName}.crt");
        string cloudP12 = Path.Combine(dir, $"{config.CloudName}.p12");

        if (!await RunCommand("openssl", $"genrsa -out \"{cloudKey}\" 2048")) return false;
        if (!await RunCommand("openssl",
            $"req -new -key \"{cloudKey}\" -out \"{cloudCsr}\" -subj \"/CN={config.CloudCN}\"")) return false;
        
        // Create CA extensions file for Cloud (can sign certificates)
        string cloudExtFile = Path.Combine(dir, "cloud_ext.cnf");
        await File.WriteAllTextAsync(cloudExtFile, 
            "basicConstraints=critical,CA:TRUE,pathlen:0\nkeyUsage=critical,keyCertSign,cRLSign");
        
        if (!await RunCommand("openssl",
            $"x509 -req -days 730 -in \"{cloudCsr}\" -CA \"{orgCert}\" -CAkey \"{orgKey}\" " +
            $"-CAcreateserial -out \"{cloudCert}\" -extfile \"{cloudExtFile}\"")) return false;
        if (!await RunCommand("openssl",
            $"pkcs12 -export -in \"{cloudCert}\" -inkey \"{cloudKey}\" -certfile \"{orgCert}\" " +
            $"-out \"{cloudP12}\" -name \"{config.CloudCN}\" -passout pass:{pw}")) return false;

        // Step 4: Create truststore with Cloud CA
        Console.WriteLine("Step 4: Creating truststore...");
        string truststorePath = Path.Combine(dir, "truststore.p12");
        
        // Create chain file for truststore
        string chainFile = Path.Combine(dir, "ca-chain.crt");
        string chainContent = await File.ReadAllTextAsync(cloudCert) + 
                             await File.ReadAllTextAsync(orgCert) + 
                             await File.ReadAllTextAsync(masterCert);
        await File.WriteAllTextAsync(chainFile, chainContent);
        
        // Import Cloud CA into truststore
        if (!await RunCommand("openssl",
            $"pkcs12 -export -nokeys -in \"{cloudCert}\" " +
            $"-out \"{truststorePath}\" -name \"{config.CloudCN}\" -passout pass:{pw}")) return false;

        // Step 5: Generate system certificates
        Console.WriteLine("Step 5: Creating system certificates...");
        foreach (var service in config.CoreServices)
        {
            Console.WriteLine($"  - {service}");
            if (!await GenerateSystemCert(config, service, cloudKey, cloudCert, orgCert, true))
                return false;
        }

        // Additional systems
        foreach (var system in config.AdditionalSystems)
        {
            Console.WriteLine($"  - {system}");
            if (!await GenerateSystemCert(config, system, cloudKey, cloudCert, orgCert, true))
                return false;
        }

        // Step 6: Generate operator certificate (no DN Qualifier)
        Console.WriteLine("Step 6: Creating Operator certificate (Sysop)...");
        if (!await GenerateSystemCert(config, config.OperatorName, cloudKey, cloudCert, orgCert, false))
            return false;

        // Cleanup intermediate files
        Console.WriteLine("\nCleaning up intermediate files...");
        foreach (var file in Directory.GetFiles(dir, "*.key"))
            File.Delete(file);
        foreach (var file in Directory.GetFiles(dir, "*.csr"))
            File.Delete(file);
        foreach (var file in Directory.GetFiles(dir, "*.crt"))
            File.Delete(file);
        foreach (var file in Directory.GetFiles(dir, "*.cnf"))
            File.Delete(file);
        foreach (var file in Directory.GetFiles(dir, "*.srl"))
            File.Delete(file);

        return true;
    }

    private async Task<bool> GenerateSystemCert(ChainConfig config, string name, 
        string caKey, string caCert, string chainCert, bool isSystem)
    {
        string dir = config.OutputDirectory;
        string pw = config.Password;
        string cn = config.GetSystemCN(name);

        string sysKey = Path.Combine(dir, $"{name}.key");
        string sysCsr = Path.Combine(dir, $"{name}.csr");
        string sysCert = Path.Combine(dir, $"{name}.crt");
        string sysP12 = Path.Combine(dir, $"{name}.p12");
        string sysExtFile = Path.Combine(dir, $"{name}_ext.cnf");

        if (!await RunCommand("openssl", $"genrsa -out \"{sysKey}\" 2048")) return false;
        
        string subject = isSystem ? $"/CN={cn}/dnQualifier=sy" : $"/CN={cn}";
        if (!await RunCommand("openssl",
            $"req -new -key \"{sysKey}\" -out \"{sysCsr}\" -subj \"{subject}\"")) return false;
        
        // Create SAN extension file for the certificate
        string sanContent = GenerateSanExtensionContent(config, name, isSystem);
        await File.WriteAllTextAsync(sysExtFile, sanContent);
        
        if (!await RunCommand("openssl",
            $"x509 -req -days 365 -in \"{sysCsr}\" -CA \"{caCert}\" -CAkey \"{caKey}\" " +
            $"-CAcreateserial -out \"{sysCert}\" -extfile \"{sysExtFile}\"")) return false;
        
        if (!await RunCommand("openssl",
            $"pkcs12 -export -in \"{sysCert}\" -inkey \"{sysKey}\" -certfile \"{chainCert}\" " +
            $"-out \"{sysP12}\" -name \"{cn}\" -passout pass:{pw}")) return false;

        return true;
    }

    /// <summary>
    /// Generates the SAN (Subject Alternative Name) extension content for OpenSSL.
    /// This includes DNS names and IP addresses commonly used in Arrowhead deployments.
    /// </summary>
    private string GenerateSanExtensionContent(ChainConfig config, string systemName, bool isSystem)
    {
        var sb = new System.Text.StringBuilder();
        
        // Basic constraints and key usage for end-entity certificate
        sb.AppendLine("basicConstraints = CA:FALSE");
        sb.AppendLine("keyUsage = digitalSignature, keyEncipherment");
        sb.AppendLine("extendedKeyUsage = serverAuth, clientAuth");
        sb.AppendLine("subjectAltName = @alt_names");
        sb.AppendLine();
        sb.AppendLine("[alt_names]");
        
        // Add DNS names - common Arrowhead service names and Docker container names
        int dnsIndex = 1;
        var dnsNames = new List<string>
        {
            "localhost",
            systemName.ToLower(),
            // Docker container name variations
            $"arrowhead-{systemName.ToLower()}",
        };
        
        // Add service-specific aliases for core services
        string lowerName = systemName.ToLower();
        if (lowerName.Contains("registry") || lowerName == "serviceregistry")
        {
            dnsNames.Add("serviceregistry");
            dnsNames.Add("service-registry");
            dnsNames.Add("arrowhead-serviceregistry");
        }
        if (lowerName.Contains("authorization") || lowerName.Contains("auth"))
        {
            dnsNames.Add("consumerauthorization");
            dnsNames.Add("consumer-authorization");
            dnsNames.Add("arrowhead-consumerauthorization");
            dnsNames.Add("authorization");
        }
        if (lowerName.Contains("orchestrat"))
        {
            dnsNames.Add("dynamicserviceorchestration");
            dnsNames.Add("serviceorchestration-dynamic");
            dnsNames.Add("arrowhead-serviceorchestration-dynamic");
            dnsNames.Add("orchestration");
        }
        if (lowerName.Contains("authentication"))
        {
            dnsNames.Add("authentication");
            dnsNames.Add("arrowhead-authentication");
        }
        
        // Add unique DNS entries
        foreach (var dns in dnsNames.Distinct())
        {
            sb.AppendLine($"DNS.{dnsIndex++} = {dns}");
        }
        
        // Add common IP addresses
        sb.AppendLine($"IP.1 = 127.0.0.1");
        sb.AppendLine($"IP.2 = ::1");
        
        return sb.ToString();
    }

    /// <summary>
    /// Generates the SAN extension content based on a Common Name (CN).
    /// Used when signing certificates without a full ChainConfig.
    /// </summary>
    private string GenerateSanExtensionContentForCn(string cn, bool isSystem)
    {
        var sb = new System.Text.StringBuilder();
        
        // Basic constraints and key usage for end-entity certificate
        sb.AppendLine("basicConstraints = CA:FALSE");
        sb.AppendLine("keyUsage = digitalSignature, keyEncipherment");
        sb.AppendLine("extendedKeyUsage = serverAuth, clientAuth");
        sb.AppendLine("subjectAltName = @alt_names");
        sb.AppendLine();
        sb.AppendLine("[alt_names]");
        
        // Extract system name from CN (first part before first dot)
        string systemName = cn.Split('.').FirstOrDefault() ?? cn;
        
        // Add DNS names
        int dnsIndex = 1;
        var dnsNames = new List<string>
        {
            "localhost",
            systemName.ToLower(),
            $"arrowhead-{systemName.ToLower()}",
        };
        
        // Add service-specific aliases
        string lowerName = systemName.ToLower();
        if (lowerName.Contains("registry") || lowerName == "serviceregistry")
        {
            dnsNames.Add("serviceregistry");
            dnsNames.Add("service-registry");
            dnsNames.Add("arrowhead-serviceregistry");
        }
        if (lowerName.Contains("authorization") || lowerName.Contains("auth"))
        {
            dnsNames.Add("consumerauthorization");
            dnsNames.Add("consumer-authorization");
            dnsNames.Add("arrowhead-consumerauthorization");
            dnsNames.Add("authorization");
        }
        if (lowerName.Contains("orchestrat"))
        {
            dnsNames.Add("dynamicserviceorchestration");
            dnsNames.Add("serviceorchestration-dynamic");
            dnsNames.Add("arrowhead-serviceorchestration-dynamic");
            dnsNames.Add("orchestration");
        }
        if (lowerName.Contains("consumer") || lowerName.Contains("provider"))
        {
            dnsNames.Add(lowerName);
        }
        
        // Add unique DNS entries
        foreach (var dns in dnsNames.Distinct())
        {
            sb.AppendLine($"DNS.{dnsIndex++} = {dns}");
        }
        
        // Add common IP addresses
        sb.AppendLine($"IP.1 = 127.0.0.1");
        sb.AppendLine($"IP.2 = ::1");
        
        return sb.ToString();
    }

    private void GenerateScripts(ChainConfig config)
    {
        Console.WriteLine("\nGenerating shell scripts (OpenSSL/keytool not found)...");
        
        string dir = config.OutputDirectory;
        Directory.CreateDirectory(dir);

        // Generate bash script
        string bashScript = GenerateBashScript(config);
        string bashPath = Path.Combine(dir, "generate_certificates.sh");
        File.WriteAllText(bashPath, bashScript);
        Console.WriteLine($"  Created: {bashPath}");

        // Generate PowerShell script
        string psScript = GeneratePowerShellScript(config);
        string psPath = Path.Combine(dir, "generate_certificates.ps1");
        File.WriteAllText(psPath, psScript);
        Console.WriteLine($"  Created: {psPath}");

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("To generate certificates, install OpenSSL and run one of these scripts.");
        Console.ResetColor();
    }

    private string GenerateBashScript(ChainConfig config)
    {
        string pw = config.Password;
        var sb = new System.Text.StringBuilder();

        sb.AppendLine("#!/bin/bash");
        sb.AppendLine("# Arrowhead Certificate Chain Generator");
        sb.AppendLine($"# Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        sb.AppendLine("set -e");
        sb.AppendLine($"PASSWORD=\"{pw}\"");
        sb.AppendLine();

        // Master
        sb.AppendLine("# Master certificate");
        sb.AppendLine($"openssl genrsa -out master.key 4096");
        sb.AppendLine($"openssl req -x509 -new -nodes -key master.key -sha256 -days 3650 -out master.crt -subj \"/CN={config.MasterCN}\"");
        sb.AppendLine($"openssl pkcs12 -export -in master.crt -inkey master.key -out master.p12 -name \"{config.MasterCN}\" -passout pass:$PASSWORD");
        sb.AppendLine();

        // Organization
        sb.AppendLine("# Organization certificate");
        sb.AppendLine($"openssl genrsa -out {config.OrganizationName}.key 4096");
        sb.AppendLine($"openssl req -new -key {config.OrganizationName}.key -out {config.OrganizationName}.csr -subj \"/CN={config.OrgCN}\"");
        sb.AppendLine($"echo 'basicConstraints=critical,CA:TRUE,pathlen:1' > org_ext.cnf");
        sb.AppendLine($"echo 'keyUsage=critical,keyCertSign,cRLSign' >> org_ext.cnf");
        sb.AppendLine($"openssl x509 -req -days 1825 -in {config.OrganizationName}.csr -CA master.crt -CAkey master.key -CAcreateserial -out {config.OrganizationName}.crt -extfile org_ext.cnf");
        sb.AppendLine($"openssl pkcs12 -export -in {config.OrganizationName}.crt -inkey {config.OrganizationName}.key -certfile master.crt -out {config.OrganizationName}.p12 -name \"{config.OrgCN}\" -passout pass:$PASSWORD");
        sb.AppendLine();

        // Cloud
        sb.AppendLine("# Cloud certificate (CA)");
        sb.AppendLine($"openssl genrsa -out {config.CloudName}.key 2048");
        sb.AppendLine($"openssl req -new -key {config.CloudName}.key -out {config.CloudName}.csr -subj \"/CN={config.CloudCN}\"");
        sb.AppendLine($"echo 'basicConstraints=critical,CA:TRUE,pathlen:0' > cloud_ext.cnf");
        sb.AppendLine($"echo 'keyUsage=critical,keyCertSign,cRLSign' >> cloud_ext.cnf");
        sb.AppendLine($"openssl x509 -req -days 730 -in {config.CloudName}.csr -CA {config.OrganizationName}.crt -CAkey {config.OrganizationName}.key -CAcreateserial -out {config.CloudName}.crt -extfile cloud_ext.cnf");
        sb.AppendLine($"openssl pkcs12 -export -in {config.CloudName}.crt -inkey {config.CloudName}.key -certfile {config.OrganizationName}.crt -out {config.CloudName}.p12 -name \"{config.CloudCN}\" -passout pass:$PASSWORD");
        sb.AppendLine();

        // Truststore
        sb.AppendLine("# Truststore");
        sb.AppendLine($"openssl pkcs12 -export -nokeys -in {config.CloudName}.crt -out truststore.p12 -name \"{config.CloudCN}\" -passout pass:$PASSWORD");
        sb.AppendLine();

        // System certificates
        sb.AppendLine("# System certificates");
        foreach (var service in config.CoreServices)
        {
            string cn = config.GetSystemCN(service);
            sb.AppendLine($"# {service}");
            sb.AppendLine($"openssl genrsa -out {service}.key 2048");
            sb.AppendLine($"openssl req -new -key {service}.key -out {service}.csr -subj \"/CN={cn}/dnQualifier=sy\"");
            
            // Generate SAN extension file for this service
            sb.AppendLine($"cat > {service}_ext.cnf << 'EOF'");
            sb.AppendLine("basicConstraints = CA:FALSE");
            sb.AppendLine("keyUsage = digitalSignature, keyEncipherment");
            sb.AppendLine("extendedKeyUsage = serverAuth, clientAuth");
            sb.AppendLine("subjectAltName = @alt_names");
            sb.AppendLine("[alt_names]");
            sb.AppendLine("DNS.1 = localhost");
            sb.AppendLine($"DNS.2 = {service.ToLower()}");
            sb.AppendLine($"DNS.3 = arrowhead-{service.ToLower()}");
            AppendServiceSpecificSans(sb, service.ToLower(), 4);
            sb.AppendLine("IP.1 = 127.0.0.1");
            sb.AppendLine("IP.2 = ::1");
            sb.AppendLine("EOF");
            
            sb.AppendLine($"openssl x509 -req -days 365 -in {service}.csr -CA {config.CloudName}.crt -CAkey {config.CloudName}.key -CAcreateserial -out {service}.crt -extfile {service}_ext.cnf");
            sb.AppendLine($"openssl pkcs12 -export -in {service}.crt -inkey {service}.key -certfile {config.CloudName}.crt -out {service}.p12 -name \"{cn}\" -passout pass:$PASSWORD");
            sb.AppendLine();
        }

        // Operator
        sb.AppendLine("# Operator certificate (Sysop)");
        string opCn = config.GetSystemCN(config.OperatorName);
        sb.AppendLine($"openssl genrsa -out {config.OperatorName}.key 2048");
        sb.AppendLine($"openssl req -new -key {config.OperatorName}.key -out {config.OperatorName}.csr -subj \"/CN={opCn}\"");
        
        // Generate SAN extension file for operator
        sb.AppendLine($"cat > {config.OperatorName}_ext.cnf << 'EOF'");
        sb.AppendLine("basicConstraints = CA:FALSE");
        sb.AppendLine("keyUsage = digitalSignature, keyEncipherment");
        sb.AppendLine("extendedKeyUsage = serverAuth, clientAuth");
        sb.AppendLine("subjectAltName = @alt_names");
        sb.AppendLine("[alt_names]");
        sb.AppendLine("DNS.1 = localhost");
        sb.AppendLine($"DNS.2 = {config.OperatorName.ToLower()}");
        sb.AppendLine("IP.1 = 127.0.0.1");
        sb.AppendLine("IP.2 = ::1");
        sb.AppendLine("EOF");
        
        sb.AppendLine($"openssl x509 -req -days 365 -in {config.OperatorName}.csr -CA {config.CloudName}.crt -CAkey {config.CloudName}.key -CAcreateserial -out {config.OperatorName}.crt -extfile {config.OperatorName}_ext.cnf");
        sb.AppendLine($"openssl pkcs12 -export -in {config.OperatorName}.crt -inkey {config.OperatorName}.key -certfile {config.CloudName}.crt -out {config.OperatorName}.p12 -name \"{opCn}\" -passout pass:$PASSWORD");
        sb.AppendLine();

        // Cleanup
        sb.AppendLine("# Cleanup");
        sb.AppendLine("rm -f *.key *.csr *.crt *.cnf *.srl");
        sb.AppendLine();
        sb.AppendLine("echo 'Certificates generated successfully!'");

        return sb.ToString();
    }

    /// <summary>
    /// Helper to append service-specific SAN DNS entries to the script based on service name.
    /// </summary>
    private void AppendServiceSpecificSans(System.Text.StringBuilder sb, string serviceName, int startIndex)
    {
        int idx = startIndex;
        
        if (serviceName.Contains("registry") || serviceName == "serviceregistry")
        {
            sb.AppendLine($"DNS.{idx++} = serviceregistry");
            sb.AppendLine($"DNS.{idx++} = service-registry");
            sb.AppendLine($"DNS.{idx++} = arrowhead-serviceregistry");
        }
        if (serviceName.Contains("authorization") || serviceName.Contains("auth"))
        {
            sb.AppendLine($"DNS.{idx++} = consumerauthorization");
            sb.AppendLine($"DNS.{idx++} = consumer-authorization");
            sb.AppendLine($"DNS.{idx++} = arrowhead-consumerauthorization");
            sb.AppendLine($"DNS.{idx++} = authorization");
        }
        if (serviceName.Contains("orchestrat"))
        {
            sb.AppendLine($"DNS.{idx++} = dynamicserviceorchestration");
            sb.AppendLine($"DNS.{idx++} = serviceorchestration-dynamic");
            sb.AppendLine($"DNS.{idx++} = arrowhead-serviceorchestration-dynamic");
            sb.AppendLine($"DNS.{idx++} = orchestration");
        }
        if (serviceName.Contains("authentication"))
        {
            sb.AppendLine($"DNS.{idx++} = authentication");
            sb.AppendLine($"DNS.{idx++} = arrowhead-authentication");
        }
    }

    private string GeneratePowerShellScript(ChainConfig config)
    {
        // Same as bash but with PowerShell syntax
        return GenerateBashScript(config)
            .Replace("#!/bin/bash", "# PowerShell Certificate Generator")
            .Replace("set -e", "$ErrorActionPreference = 'Stop'")
            .Replace("PASSWORD=", "$PASSWORD = ")
            .Replace("$PASSWORD", "$PASSWORD")
            .Replace("rm -f", "Remove-Item -Force")
            .Replace("echo '", "Write-Output '");
    }

    private async Task<bool> RunCommand(string command, string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = command,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null) return false;

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                string error = await process.StandardError.ReadToEndAsync();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"    Error: {error}");
                Console.ResetColor();
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"    Error running {command}: {ex.Message}");
            Console.ResetColor();
            return false;
        }
    }
}
