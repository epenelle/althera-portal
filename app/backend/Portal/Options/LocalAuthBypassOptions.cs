namespace Portal.Options;

public sealed class LocalAuthBypassOptions
{
    public const string SectionName = "LocalAuthBypass";

    public bool Enabled { get; set; }
}
