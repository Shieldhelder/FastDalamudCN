using System.Net;
using FastDalamudCN.Network.Proxy;
using Xunit;

namespace FastDalamudCN.Tests;

public class ConfigurableHttpProxyTests
{
    [Theory]
    [InlineData("http://127.0.0.1:7890", "http://127.0.0.1:7890/")]
    [InlineData("127.0.0.1:7890", "http://127.0.0.1:7890/")]
    [InlineData("  localhost:10809  ", "http://localhost:10809/")]
    [InlineData("HTTP://[::1]:7890/", "http://[::1]:7890/")]
    public void TryNormalizeHttpProxyUriAcceptsValidInputs(string raw, string expected)
    {
        var ok = ConfigurableHttpProxy.TryNormalizeHttpProxyUri(raw, out var uri, out var error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(expected, uri?.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("socks5://127.0.0.1:7890")]
    [InlineData("https://127.0.0.1:7890")]
    [InlineData("http://127.0.0.1")]
    [InlineData("127.0.0.1")]
    [InlineData("http://127.0.0.1:99999")]
    public void TryNormalizeHttpProxyUriRejectsInvalidInputs(string raw)
    {
        var ok = ConfigurableHttpProxy.TryNormalizeHttpProxyUri(raw, out var uri, out var error);

        Assert.False(ok);
        Assert.Null(uri);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void SwitchesBetweenSystemProxyAndCustomHttpProxyDynamically()
    {
        var systemProxy = new WebProxy("http://10.0.0.1:8080");
        var config = new Configuration
        {
            ProxyMode = NetworkProxyMode.System,
            CustomHttpProxyUrl = "http://127.0.0.1:7890",
        };
        var proxy = new ConfigurableHttpProxy(config, () => systemProxy);
        var destination = new Uri("https://github.com/decorwdyun/DalamudPlugins");

        Assert.Equal(new Uri("http://10.0.0.1:8080/"), proxy.GetProxy(destination));
        Assert.False(proxy.IsBypassed(destination));

        config.ProxyMode = NetworkProxyMode.CustomHttp;
        Assert.Equal(new Uri("http://127.0.0.1:7890/"), proxy.GetProxy(destination));
        Assert.False(proxy.IsBypassed(destination));
        Assert.True(proxy.IsBypassed(new Uri("http://localhost:8080/test")));

        config.CustomHttpProxyUrl = "127.0.0.1:10809";
        Assert.Equal(new Uri("http://127.0.0.1:10809/"), proxy.GetProxy(destination));

        config.CustomHttpProxyUrl = "invalid-proxy";
        Assert.True(proxy.IsBypassed(destination));
        Assert.Null(proxy.GetProxy(destination));

        config.ProxyMode = NetworkProxyMode.Direct;
        Assert.True(proxy.IsBypassed(destination));
        Assert.Null(proxy.GetProxy(destination));
    }
}
