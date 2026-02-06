using System.Text.Json.Serialization;
using Arrowhead.Client.Dto.Common;

namespace Arrowhead.Client.Dto.Authorization;

// ============================================================================
// Consumer Authorization DTOs (ah5)
// These are used to create authorization policies that allow consumers to 
// access provider services. Required for Dynamic Orchestration.
// ============================================================================

/// <summary>
/// Target type for authorization.
/// </summary>
public static class AuthorizationTargetType
{
    public const string ServiceDef = "SERVICE_DEF";
    public const string EventType = "EVENT_TYPE";
}

/// <summary>
/// Authorization policy types.
/// </summary>
public static class AuthorizationPolicyType
{
    /// <summary>
    /// Allow all consumers.
    /// </summary>
    public const string All = "ALL";
    
    /// <summary>
    /// Only allow consumers in the whitelist.
    /// </summary>
    public const string Whitelist = "WHITELIST";
    
    /// <summary>
    /// Allow all consumers except those in the blacklist.
    /// </summary>
    public const string Blacklist = "BLACKLIST";
    
    /// <summary>
    /// Allow consumers based on their metadata.
    /// </summary>
    public const string SysMetadata = "SYS_METADATA";
}

/// <summary>
/// Authorization level.
/// </summary>
public static class AuthorizationLevel
{
    /// <summary>
    /// Management level - set by operators/admins via /authorization/mgmt/grant.
    /// </summary>
    public const string Mgmt = "MGMT";
    
    /// <summary>
    /// Provider level - set by providers via /authorization/authorization/grant.
    /// </summary>
    public const string Provider = "PROVIDER";
}

/// <summary>
/// Request DTO for granting authorization at management level.
/// Used with POST /consumerauthorization/authorization/mgmt/grant
/// </summary>
public class AuthorizationMgmtGrantListRequestDto
{
    [JsonPropertyName("list")]
    public List<AuthorizationMgmtGrantRequestDto> List { get; set; } = new();
}

/// <summary>
/// Single management-level authorization grant request.
/// </summary>
public class AuthorizationMgmtGrantRequestDto
{
    /// <summary>
    /// Cloud identifier. Use "LOCAL" for local cloud.
    /// </summary>
    [JsonPropertyName("cloud")]
    public string Cloud { get; set; } = "LOCAL";

    /// <summary>
    /// The provider system name.
    /// </summary>
    [JsonPropertyName("provider")]
    public string Provider { get; set; } = string.Empty;

    /// <summary>
    /// Target type: "SERVICE_DEF" or "EVENT_TYPE".
    /// </summary>
    [JsonPropertyName("targetType")]
    public string TargetType { get; set; } = AuthorizationTargetType.ServiceDef;

    /// <summary>
    /// The target name (service definition name or event type name).
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Optional description for this authorization rule.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// Default policy that applies to all scopes.
    /// </summary>
    [JsonPropertyName("defaultPolicy")]
    public AuthorizationPolicyRequestDto? DefaultPolicy { get; set; }

    /// <summary>
    /// Scoped policies for specific operations/scopes.
    /// Key is the scope name, value is the policy.
    /// </summary>
    [JsonPropertyName("scopedPolicies")]
    public Dictionary<string, AuthorizationPolicyRequestDto>? ScopedPolicies { get; set; }
}

/// <summary>
/// Request DTO for granting authorization at provider level.
/// Used with POST /consumerauthorization/authorization/grant (by providers)
/// </summary>
public class AuthorizationGrantListRequestDto
{
    [JsonPropertyName("list")]
    public List<AuthorizationGrantRequestDto> List { get; set; } = new();
}

/// <summary>
/// Single provider-level authorization grant request.
/// </summary>
public class AuthorizationGrantRequestDto
{
    /// <summary>
    /// Cloud identifier. Use "LOCAL" for local cloud.
    /// </summary>
    [JsonPropertyName("cloud")]
    public string Cloud { get; set; } = "LOCAL";

    /// <summary>
    /// Target type: "SERVICE_DEF" or "EVENT_TYPE".
    /// </summary>
    [JsonPropertyName("targetType")]
    public string TargetType { get; set; } = AuthorizationTargetType.ServiceDef;

    /// <summary>
    /// The target name (service definition name or event type name).
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Optional description for this authorization rule.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// Default policy that applies to all scopes.
    /// </summary>
    [JsonPropertyName("defaultPolicy")]
    public AuthorizationPolicyRequestDto? DefaultPolicy { get; set; }

    /// <summary>
    /// Scoped policies for specific operations/scopes.
    /// Key is the scope name, value is the policy.
    /// </summary>
    [JsonPropertyName("scopedPolicies")]
    public Dictionary<string, AuthorizationPolicyRequestDto>? ScopedPolicies { get; set; }
}

/// <summary>
/// Authorization policy request DTO.
/// </summary>
public class AuthorizationPolicyRequestDto
{
    /// <summary>
    /// Policy type: "ALL", "WHITELIST", "BLACKLIST", or "SYS_METADATA".
    /// </summary>
    [JsonPropertyName("policyType")]
    public string PolicyType { get; set; } = AuthorizationPolicyType.All;

    /// <summary>
    /// List of system names for WHITELIST or BLACKLIST policies.
    /// </summary>
    [JsonPropertyName("policyList")]
    public List<string>? PolicyList { get; set; }

    /// <summary>
    /// Metadata requirements for SYS_METADATA policy.
    /// </summary>
    [JsonPropertyName("policyMetadataRequirement")]
    public MetadataRequirementDto? PolicyMetadataRequirement { get; set; }
}

/// <summary>
/// Response DTO for authorization grants.
/// </summary>
public class AuthorizationPolicyListResponseDto
{
    [JsonPropertyName("entries")]
    public List<AuthorizationPolicyResponseDto> Entries { get; set; } = new();

    [JsonPropertyName("count")]
    public long Count { get; set; }
}

/// <summary>
/// Single authorization policy response.
/// </summary>
public class AuthorizationPolicyResponseDto
{
    [JsonPropertyName("instanceId")]
    public string InstanceId { get; set; } = string.Empty;

    [JsonPropertyName("level")]
    public string Level { get; set; } = string.Empty;

    [JsonPropertyName("cloud")]
    public string? Cloud { get; set; }

    [JsonPropertyName("provider")]
    public string? Provider { get; set; }

    [JsonPropertyName("targetType")]
    public string TargetType { get; set; } = string.Empty;

    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("defaultPolicy")]
    public AuthorizationPolicyDto? DefaultPolicy { get; set; }

    [JsonPropertyName("scopedPolicies")]
    public Dictionary<string, AuthorizationPolicyDto>? ScopedPolicies { get; set; }

    [JsonPropertyName("createdBy")]
    public string? CreatedBy { get; set; }

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }
}

/// <summary>
/// Authorization policy DTO (response format).
/// </summary>
public class AuthorizationPolicyDto
{
    [JsonPropertyName("policyType")]
    public string PolicyType { get; set; } = string.Empty;

    [JsonPropertyName("policyList")]
    public List<string>? PolicyList { get; set; }

    [JsonPropertyName("policyMetadataRequirement")]
    public MetadataRequirementDto? PolicyMetadataRequirement { get; set; }
}
