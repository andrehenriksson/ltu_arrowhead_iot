namespace ArrowheadCertificateGenerator;

public class ChainConfig
{
    public string OrganizationName { get; set; } = "Company";
    public string CloudName { get; set; } = "TestCloud";
    public string DomainSuffix { get; set; } = "arrowhead.eu";
    public string OutputDirectory { get; set; } = "./certificates";
    public string Password { get; set; } = "changeit";
    public string[] CoreServices { get; set; } = { "ServiceRegistry", "Authorization", "Orchestration", "Authentication" };
    public List<string> AdditionalSystems { get; set; } = new();
    public string OperatorName { get; set; } = "Sysop";

    public string MasterCN => DomainSuffix;
    public string OrgCN => $"{OrganizationName}.{DomainSuffix}";
    public string CloudCN => $"{CloudName}.{OrganizationName}.{DomainSuffix}";
    
    public string GetSystemCN(string systemName) => $"{systemName}.{CloudName}.{OrganizationName}.{DomainSuffix}";
}
