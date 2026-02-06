namespace ArrowheadConnectionTester;

public enum AuthenticationMethod
{
    Certificate,
    Declared,
    Outsourced,
    None
}

public class AuthConfig
{
    public AuthenticationMethod Method { get; set; }
    
    // For Certificate auth
    public string? CertificatePath { get; set; }
    public string? CertificatePassword { get; set; }
    public string? TruststorePath { get; set; }
    public string? TruststorePassword { get; set; }
    
    // For Declared auth
    public string? SystemName { get; set; }
    
    // For Outsourced auth
    public string? Token { get; set; }

    public string GetAuthorizationHeader()
    {
        return Method switch
        {
            AuthenticationMethod.Declared => $"Bearer SYSTEM//{SystemName}",
            AuthenticationMethod.Outsourced => $"Bearer IDENTITY-TOKEN//{Token}",
            _ => ""
        };
    }
}

public class TestResult
{
    public bool EchoSuccess { get; set; }
    public string? EchoResponse { get; set; }
    public string? EchoError { get; set; }
    public int? EchoStatusCode { get; set; }
    
    public bool OpenApiSuccess { get; set; }
    public string? OpenApiError { get; set; }
}
