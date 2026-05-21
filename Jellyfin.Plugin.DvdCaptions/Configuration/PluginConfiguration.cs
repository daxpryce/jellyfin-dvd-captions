using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.DvdCaptions.Configuration;

/// <summary>
/// Plugin configuration.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PluginConfiguration"/> class.
    /// </summary>
    public PluginConfiguration()
    {
        EnableAutomaticExtraction = true;
    }

    /// <summary>
    /// Gets or sets a value indicating whether automatic CEA-608/708 extraction is enabled.
    /// </summary>
    public bool EnableAutomaticExtraction { get; set; }
}
