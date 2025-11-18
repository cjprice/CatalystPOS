using System;

namespace CatalystPOS.Auth;

public sealed class CognitoOptions
{
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string? MetadataAddress { get; set; }
    public string? Audience { get; set; }
}





