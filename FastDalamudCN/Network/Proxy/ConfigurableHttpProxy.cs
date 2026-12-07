using System.Net;

namespace FastDalamudCN.Network.Proxy;

internal sealed class ConfigurableHttpProxy : IWebProxy
{
    private readonly Configuration _configuration;
    private readonly Func<IWebProxy> _systemProxyProvider;

    private string? _cachedRawUrl;
    private WebProxy? _cachedCustomProxy;

    public ConfigurableHttpProxy(Configuration configuration)
        : this(configuration, static () => HttpClient.DefaultProxy)
    {
    }

    internal ConfigurableHttpProxy(Configuration configuration, Func<IWebProxy> systemProxyProvider)
    {
        _configuration = configuration;
        _systemProxyProvider = systemProxyProvider;
    }

    public ICredentials? Credentials
    {
        get => GetActiveProxy()?.Credentials;
        set
        {
            if (GetActiveProxy() is { } proxy)
            {
                proxy.Credentials = value;
            }
        }
    }

    public Uri? GetProxy(Uri destination)
    {
        return GetActiveProxy()?.GetProxy(destination);
    }

    public bool IsBypassed(Uri host)
    {
        var proxy = GetActiveProxy();
        return proxy is null || proxy.IsBypassed(host);
    }

    public static bool TryNormalizeHttpProxyUri(string? rawUrl, out Uri? proxyUri, out string? errorMessage)
    {
        proxyUri = null;
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            errorMessage = "请输入 HTTP 代理地址，例如 http://127.0.0.1:7890";
            return false;
        }

        var trimmed = rawUrl.Trim();
        var candidate = trimmed.Contains("://", StringComparison.Ordinal)
            ? trimmed
            : $"http://{trimmed}";

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            errorMessage = "代理地址格式无效，例如 http://127.0.0.1:7890";
            return false;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "仅支持 HTTP 代理（http://）";
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host) || uri.IsDefaultPort && !HasExplicitPort(candidate))
        {
            errorMessage = "请指定有效的代理端口，例如 http://127.0.0.1:7890";
            return false;
        }

        if (uri.Port is < 1 or > 65535)
        {
            errorMessage = "代理端口必须在 1 到 65535 之间";
            return false;
        }

        proxyUri = new UriBuilder(Uri.UriSchemeHttp, uri.Host, uri.Port).Uri;
        return true;
    }

    private IWebProxy? GetActiveProxy()
    {
        if (_configuration.ProxyMode == NetworkProxyMode.Direct)
        {
            return null;
        }

        if (_configuration.ProxyMode != NetworkProxyMode.CustomHttp)
        {
            return _systemProxyProvider();
        }

        var rawUrl = _configuration.CustomHttpProxyUrl;
        if (!string.Equals(rawUrl, _cachedRawUrl, StringComparison.Ordinal))
        {
            _cachedRawUrl = rawUrl;
            _cachedCustomProxy = TryNormalizeHttpProxyUri(rawUrl, out var proxyUri, out _)
                ? new WebProxy(proxyUri!, BypassOnLocal: true)
                : null;
        }

        return _cachedCustomProxy;
    }

    private static bool HasExplicitPort(string candidate)
    {
        var schemeIndex = candidate.IndexOf("://", StringComparison.Ordinal);
        var authorityStart = schemeIndex >= 0 ? schemeIndex + 3 : 0;
        var pathStart = candidate.IndexOf('/', authorityStart);
        var authority = pathStart >= 0 ? candidate[authorityStart..pathStart] : candidate[authorityStart..];

        // 兼容 IPv6 [::1]:7890 与 IPv4/主机名 127.0.0.1:7890
        var lastColon = authority.LastIndexOf(':');
        var lastBracket = authority.LastIndexOf(']');
        return lastColon > lastBracket && lastColon < authority.Length - 1;
    }
}
