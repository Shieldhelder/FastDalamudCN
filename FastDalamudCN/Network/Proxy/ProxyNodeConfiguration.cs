using System.Text.Json;

namespace FastDalamudCN.Network.Proxy;

internal static class ProxyNodeConfiguration
{
    public const string ProbeFileUrl =
        "https://github.com/decorwdyun/DalamudPlugins/blob/main/FastDalamudCN/random.bin";

    public const string RemoteNodesUrl =
        "https://raw.githubusercontent.com/decorwdyun/FuckDalamudCN/master/proxy-nodes.json";

    public static string[] CreateBootstrapNodes() =>
    [
        "https://gh-proxy.org/",
        "https://v4.gh-proxy.org/",
        "https://v6.gh-proxy.org/",
        "https://axisnow.gh-proxy.org/",
        "https://cdn.gh-proxy.org/"
    ];

    public static async Task<string[]> ReadRemoteNodesAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        var prefixes = await JsonSerializer.DeserializeAsync<string?[]>(stream, cancellationToken: cancellationToken);

        return (prefixes ?? [])
            .Select(NormalizePrefix)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    internal static string? NormalizePrefix(string? prefix)
    {
        if (!Uri.TryCreate(prefix, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            uri.AbsolutePath != "/" || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
        {
            return null;
        }

        return uri.GetLeftPart(UriPartial.Authority) + "/";
    }

    internal static bool TryNormalizeUserNode(string? rawInput, out string? normalizedPrefix, out string? errorMessage)
    {
        normalizedPrefix = null;
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(rawInput))
        {
            errorMessage = "请输入加速节点地址，例如 https://example.com/";
            return false;
        }

        var trimmed = rawInput.Trim();
        var candidate = trimmed.Contains("://", StringComparison.Ordinal)
            ? trimmed
            : $"https://{trimmed}";

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            errorMessage = "节点地址格式无效，例如 https://example.com/";
            return false;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "加速节点仅支持 HTTPS（https://）";
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            errorMessage = "请输入有效的域名或主机名";
            return false;
        }

        if (uri.AbsolutePath != "/" || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
        {
            errorMessage = "加速节点地址仅支持根路径（例如 https://example.com/），不支持子路径或参数";
            return false;
        }

        normalizedPrefix = uri.GetLeftPart(UriPartial.Authority) + "/";
        return true;
    }
}
