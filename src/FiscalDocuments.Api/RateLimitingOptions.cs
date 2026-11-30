namespace FiscalDocuments.Api;

public sealed class RateLimitingOptions
{
    public const string Section = "RateLimiting";

    public int UploadsPerMinute { get; set; }
}
