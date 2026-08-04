namespace AutoCare.Configuration;

public sealed class DevelopmentSeedOptions
{
    public const string SectionName = "DevelopmentSeed";

    public bool Enabled { get; set; }

    public string DemoPassword { get; set; } = "AutoCareDev123!";
}
