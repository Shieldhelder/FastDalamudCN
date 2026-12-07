using Newtonsoft.Json;
using Xunit;

namespace FastDalamudCN.Tests;

public class ConfigurationTests
{
    [Fact]
    public void CloudflarePreferredIpAndDohFallbackDefaultToEnabledForNewAndExistingConfigs()
    {
        var fresh = new Configuration();
        Assert.True(fresh.EnableCloudflarePreferredIp);
        Assert.True(fresh.EnableDohFallback);

        var existing = JsonConvert.DeserializeObject<Configuration>("{\"Version\":1,\"EnableFastGithub\":false}")!;

        Assert.True(existing.EnableCloudflarePreferredIp);
        Assert.True(existing.EnableDohFallback);
        Assert.False(existing.EnableFastGithub);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    public void SavesNetworkPreferencesIndependently(
        bool preferCloudflare,
        bool accelerateGithub,
        bool enableDohFallback)
    {
        var config = new Configuration
        {
            EnableCloudflarePreferredIp = preferCloudflare,
            EnableFastGithub = accelerateGithub,
            EnableDohFallback = enableDohFallback
        };

        var loaded = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(config))!;

        Assert.Equal(preferCloudflare, loaded.EnableCloudflarePreferredIp);
        Assert.Equal(accelerateGithub, loaded.EnableFastGithub);
        Assert.Equal(enableDohFallback, loaded.EnableDohFallback);
    }

    [Fact]
    public void ProxyModeDefaultsToSystemForNewAndExistingConfigs()
    {
        var fresh = new Configuration();
        Assert.Equal(NetworkProxyMode.System, fresh.ProxyMode);
        Assert.Equal("http://127.0.0.1:7890", fresh.CustomHttpProxyUrl);

        var existing = JsonConvert.DeserializeObject<Configuration>("{\"Version\":1,\"EnableFastGithub\":true}")!;
        Assert.Equal(NetworkProxyMode.System, existing.ProxyMode);
        Assert.Equal("http://127.0.0.1:7890", existing.CustomHttpProxyUrl);
    }

    [Fact]
    public void SavesCustomHttpProxySettings()
    {
        var config = new Configuration
        {
            ProxyMode = NetworkProxyMode.CustomHttp,
            CustomHttpProxyUrl = "http://127.0.0.1:10809",
        };

        var loaded = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(config))!;

        Assert.Equal(NetworkProxyMode.CustomHttp, loaded.ProxyMode);
        Assert.Equal("http://127.0.0.1:10809", loaded.CustomHttpProxyUrl);
    }

    [Fact]
    public void SavesCustomAndDisabledProxyNodes()
    {
        var config = new Configuration
        {
            CustomProxyNodes = ["https://coast.example.com/"],
            DisabledProxyNodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "https://gh-proxy.org/" },
        };

        var loaded = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(config))!;

        Assert.Single(loaded.CustomProxyNodes);
        Assert.Equal("https://coast.example.com/", loaded.CustomProxyNodes[0]);
        Assert.Contains("https://gh-proxy.org/", loaded.DisabledProxyNodes);
        Assert.False(loaded.EnableRemoteProxyNodes);
    }
}
