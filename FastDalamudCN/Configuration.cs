using Dalamud.Configuration;

namespace FastDalamudCN;

public enum NetworkProxyMode
{
    System = 0,
    CustomHttp = 1,
    Direct = 2,
}

public sealed class Configuration : IPluginConfiguration
{
    public bool EnableFastGithub { get; set; } = true;
    public bool EnableCloudflarePreferredIp { get; set; } = true;
    public bool EnableDohFallback { get; set; } = true;
    public bool EnableMainRepoPluginLocalization { get; set; } = true;
    public bool EnablePluginManifestCache { get; set; } = true;
    public NetworkProxyMode ProxyMode { get; set; } = NetworkProxyMode.System;
    public string CustomHttpProxyUrl { get; set; } = "http://127.0.0.1:7890";
    public List<string> CustomProxyNodes { get; set; } = [];
    public HashSet<string> DisabledProxyNodes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool EnableRemoteProxyNodes { get; set; } = false;
    public int Version { get; set; } = 1;
}