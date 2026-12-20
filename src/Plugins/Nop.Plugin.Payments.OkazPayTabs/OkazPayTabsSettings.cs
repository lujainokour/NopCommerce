using Nop.Core.Configuration;

namespace Nop.Plugin.Payments.OkazPayTabs;

public class OkazPayTabsSettings : ISettings
{
    public int ProfileId { get; set; }
    public string ProtectedServerKey { get; set; }
    public bool ConfirmedTestProfile { get; set; }
}

public sealed record ConfigurationModel(int ProfileId = 0, bool ConfirmedTestProfile = false, bool HasKey = false, string ServerKey = "", string Error = "", bool Saved = false);
