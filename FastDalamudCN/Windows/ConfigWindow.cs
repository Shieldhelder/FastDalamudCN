using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Utility;
using FastDalamudCN.Network;
using FastDalamudCN.Network.Abstractions;
using FastDalamudCN.Network.Proxy;

namespace FastDalamudCN.Windows;

internal class ConfigWindow : Window
{
    private readonly Configuration _configuration;
    private readonly GithubProxyProvider _proxyProvider;
    private readonly ProxyStatistics _proxyStatistics;
    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly IHttpCacheService _httpCacheService;
    private readonly DnsResolver _dnsResolver;

    private DateTime _lastCanCheckTime = DateTime.MinValue;
    private string _customHttpProxyInput;
    private string? _proxyConfigError;
    private string _customNodeInput = string.Empty;
    private string? _customNodeError;

    public ConfigWindow(
        IDalamudPluginInterface pluginInterface,
        Configuration configuration,
        GithubProxyProvider proxyProvider,
        ProxyStatistics proxyStatistics,
        IHttpCacheService httpCacheService,
        DnsResolver dnsResolver
    ) : base("FastDalamudCN - 配置")
    {
        _pluginInterface = pluginInterface;
        _configuration = configuration;
        _proxyProvider = proxyProvider;
        _proxyStatistics = proxyStatistics;
        _httpCacheService = httpCacheService;
        _dnsResolver = dnsResolver;
        _customHttpProxyInput = _configuration.CustomHttpProxyUrl ?? string.Empty;
        Flags = ImGuiWindowFlags.AlwaysAutoResize;
        SizeCondition = ImGuiCond.Always;
    }

    private void Save()
    {
        _pluginInterface.SavePluginConfig(_configuration);
    }

    public override void Draw()
    {
        using var tabBar = ImRaii.TabBar("FastDalamudCNConfigTabs");
        if (!tabBar)
            return;

        DrawNetworkTab();
        DrawAboutTab();
    }

    private void DrawNetworkTab()
    {
        using var tab = ImRaii.TabItem("网络相关##FastGithubTab-Network");
        if (!tab)
            return;
        ImGui.AlignTextToFramePadding();

        var enableFastGithub = _configuration.EnableFastGithub;
        if (ImGui.Checkbox("开启卫月第三方 GitHub 仓库加速",
                ref enableFastGithub))
        {
            _configuration.EnableFastGithub = enableFastGithub;
            _httpCacheService.ClearCache();
            Save();
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker("通过反向代理加速 GitHub 仓库的加载与下载。");

        var enableCloudflarePreferredIp = _configuration.EnableCloudflarePreferredIp;
        if (ImGui.Checkbox("使用 Cloudflare 优选 IP", ref enableCloudflarePreferredIp))
        {
            _configuration.EnableCloudflarePreferredIp = enableCloudflarePreferredIp;
            Save();
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker("新建连接时，如果目标域名的 IPv4 地址全部属于 Cloudflare，会先尝试优选 IP，并保留原始地址作为备选。");

        var enableDohFallback = _configuration.EnableDohFallback;
        if (ImGui.Checkbox("DNS 异常时使用 DoH 兜底", ref enableDohFallback))
        {
            _configuration.EnableDohFallback = enableDohFallback;
            _dnsResolver.ClearCache();
            Save();
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker("默认仍使用系统 DNS；仅当解析失败、返回异常 IP，或建连/证书校验异常时，才使用大陆 DoH（阿里 / 腾讯 DNS）尝试修复。\n不影响系统代理与 TUN Fake-IP。");

        var enableMainRepoPluginLocalization = _configuration.EnableMainRepoPluginLocalization;
        if (ImGui.Checkbox("开启主库插件简介翻译",
                ref enableMainRepoPluginLocalization))
        {
            _configuration.EnableMainRepoPluginLocalization = enableMainRepoPluginLocalization;
            _httpCacheService.ClearCache();
            Save();
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker("只会翻译主库插件\n纯机翻，对效果别期待太多");

        var enablePluginManifestCache = _configuration.EnablePluginManifestCache;
        if (ImGui.Checkbox("开启缓存",
                ref enablePluginManifestCache))
        {
            _configuration.EnablePluginManifestCache = enablePluginManifestCache;
            _httpCacheService.ClearCache();
            Save();
        }

        if (enablePluginManifestCache)
        {
            ImGui.SameLine();
            if (ImGui.Button("清除缓存"))
            {
                _httpCacheService.ClearCache();
                _dnsResolver.ClearCache();
            }
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker("Github 仓库缓存15分钟，其他仓库5分钟，缓存只会被使用4次\n开启后在短时间内重复打开插件管理器将无需等待（推荐开启）");

        DrawProxyModeSettings();


        var statistics = _proxyStatistics.Current;
        ImGui.TextColored(ImGuiColors.HealerGreen,
            $"累计加速 {statistics.AcceleratedCount:N0} 次，代理下载 {Util.FormatBytes(statistics.DownloadedBytes)}");


        if (ImGui.TreeNodeEx("FAQS###FastDalamudCN-Notes"))
        {
            if (ImGui.TreeNode("新添加第三方裤链后第一次刷新很慢?"))
            {
                ImGui.TextWrapped("这是正常的，因为添加新裤链时，FDCN 还未来得及接管，这时候包括此前已接管的旧裤链也会失效");
                ImGui.TextWrapped("也就是说：这时候的速度基本等于你没开 FDCN 时本应有的速度");
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.TreePop();
            }
    
            ImGui.Spacing();
    
            if (ImGui.TreeNode("插件 Github 加速和主库翻译的工作原理?"))
            {
                ImGui.TextWrapped("Github 加速工作原理为劫持卫月本体的网络请求，将访问 Github 服务的请求重定向到内置的反代服务器");
                ImGui.TextWrapped("主库翻译的工作原理也是劫持访问主库的网络请求，直接在本机处理服务器响应，将插件简介替换为插件内置的翻译");
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.TreePop();
            }
    
            ImGui.Spacing();
            ImGui.TreePop();
        }
    
        ImGui.Separator();

        if (ImGui.CollapsingHeader("GitHub 加速节点###FastDalamudCN-Debug", ImGuiTreeNodeFlags.DefaultOpen))
        {
            DrawProxyNodesSection();
        }
    }

    private void DrawProxyNodesSection()
    {
        ImGui.TextUnformatted("勾选要使用的加速节点，也可添加自定义加速地址：");
        ImGui.SameLine();
        ImGuiComponents.HelpMarker(
            $"已勾选的节点会自动测速并择优使用；取消勾选默认节点即可仅使用你添加的私有节点。{Environment.NewLine}" +
            $"自定义节点支持输入域名或完整 HTTPS 地址（如 https://example.com/）。");

        ImGui.SetNextItemWidth(260f);
        var submitted = ImGui.InputTextWithHint(
            "##CustomProxyNodeInput",
            "https://example.com/",
            ref _customNodeInput,
            256,
            ImGuiInputTextFlags.EnterReturnsTrue);

        ImGui.SameLine();
        if (ImGui.Button("添加节点") || submitted)
        {
            TryAddCustomProxyNode();
        }

        ImGui.SameLine();
        ImGui.BeginDisabled(_lastCanCheckTime > DateTime.Now);
        var buttonText = _lastCanCheckTime > DateTime.Now
            ? $"冷却中 ({(_lastCanCheckTime - DateTime.Now).Seconds}s)"
            : "立即测速";
        if (ImGui.Button(buttonText))
        {
#if !DEBUG
            _lastCanCheckTime = DateTime.Now.AddSeconds(20);
#endif
            _ = _proxyProvider.CheckProxiesAsync(force: true, refreshConfiguration: true);
        }
        ImGui.EndDisabled();

        if (!string.IsNullOrEmpty(_customNodeError))
        {
            ImGui.TextColored(ImGuiColors.DalamudRed, _customNodeError);
        }

        var enableRemoteProxyNodes = _configuration.EnableRemoteProxyNodes;
        if (ImGui.Checkbox("自动拉取原作者远端节点列表", ref enableRemoteProxyNodes))
        {
            _configuration.EnableRemoteProxyNodes = enableRemoteProxyNodes;
            _httpCacheService.ClearCache();
            _proxyProvider.SyncConfiguredNodes();
            Save();
            if (enableRemoteProxyNodes)
            {
                _ = _proxyProvider.CheckProxiesAsync(force: true, refreshConfiguration: true);
            }
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker("默认关闭，避免占用原作者远端节点资源。开启后会将原作者仓库的节点列表追加到下方。");

        ImGui.Separator();

        var knownNodes = _proxyProvider.GetAllKnownNodes();
        var latencies = _proxyProvider.ProxyLatencies;
        string? nodeToRemove = null;

        for (var i = 0; i < knownNodes.Count; i++)
        {
            var node = knownNodes[i];
            var isCustom = _configuration.CustomProxyNodes.Contains(node, StringComparer.OrdinalIgnoreCase);
            var enabled = _proxyProvider.IsNodeEnabled(node);

            if (ImGui.Checkbox($"##ProxyNodeEnabled_{i}", ref enabled))
            {
                SetProxyNodeEnabled(node, enabled);
            }

            ImGui.SameLine();
            if (!enabled)
            {
                ImGui.TextColored(ImGuiColors.DalamudGrey, $"{node}（已禁用）");
            }
            else
            {
                var status = _proxyProvider.GetNodeProbeStatus(node);
                switch (status)
                {
                    case ProxyNodeProbeStatus.Probing:
                        ImGui.TextColored(ImGuiColors.DalamudYellow, $"{node}：测速中...");
                        break;
                    case ProxyNodeProbeStatus.NotChecked:
                        ImGui.TextColored(ImGuiColors.DalamudGrey, $"{node}：等待测速");
                        break;
                    case ProxyNodeProbeStatus.Available when latencies.TryGetValue(node, out var latency) &&
                                                           latency < GithubProxyProvider.MaxProxyLatencyMs:
                        ImGui.TextUnformatted($"{node}：{latency}ms");
                        break;
                    default:
                        ImGui.TextColored(ImGuiColors.DalamudRed, $"{node}：不可用");
                        break;
                }
            }

            if (isCustom)
            {
                ImGui.SameLine();
                ImGui.TextColored(ImGuiColors.TankBlue, "[自定义]");
                ImGui.SameLine();
                if (ImGui.SmallButton($"删除##DeleteProxyNode_{i}"))
                {
                    nodeToRemove = node;
                }
            }
        }

        if (nodeToRemove is not null)
        {
            RemoveCustomProxyNode(nodeToRemove);
        }
    }

    private void TryAddCustomProxyNode()
    {
        if (!ProxyNodeConfiguration.TryNormalizeUserNode(_customNodeInput, out var normalized, out var error))
        {
            _customNodeError = error;
            return;
        }

        var existingKnown = _proxyProvider.GetAllKnownNodes();
        if (existingKnown.Contains(normalized!, StringComparer.OrdinalIgnoreCase))
        {
            _customNodeError = "该加速节点已在列表中";
            return;
        }

        _configuration.CustomProxyNodes.Add(normalized!);
        _configuration.DisabledProxyNodes.Remove(normalized!);
        _customNodeInput = string.Empty;
        _customNodeError = null;
        ApplyProxyNodesChange(triggerProbe: true);
    }

    private void SetProxyNodeEnabled(string node, bool enabled)
    {
        if (enabled)
        {
            _configuration.DisabledProxyNodes.Remove(node);
        }
        else
        {
            _configuration.DisabledProxyNodes.Add(node);
        }

        ApplyProxyNodesChange(triggerProbe: enabled);
    }

    private void RemoveCustomProxyNode(string node)
    {
        _configuration.CustomProxyNodes.RemoveAll(n => string.Equals(n, node, StringComparison.OrdinalIgnoreCase));
        _configuration.DisabledProxyNodes.Remove(node);
        ApplyProxyNodesChange(triggerProbe: false);
    }

    private void ApplyProxyNodesChange(bool triggerProbe)
    {
        _httpCacheService.ClearCache();
        _proxyProvider.SyncConfiguredNodes();
        Save();
        if (triggerProbe)
        {
            _ = _proxyProvider.CheckProxiesAsync(force: true);
        }
    }

    private void DrawProxyModeSettings()
    {
        ImGui.Separator();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("代理设置：");
        ImGui.SameLine();

        var isSystemMode = _configuration.ProxyMode == NetworkProxyMode.System;
        if (ImGui.RadioButton("自动识别", isSystemMode) && !isSystemMode)
        {
            _configuration.ProxyMode = NetworkProxyMode.System;
            _proxyConfigError = null;
            ApplyProxySettingsChange();
        }

        ImGui.SameLine();

        var isCustomHttpMode = _configuration.ProxyMode == NetworkProxyMode.CustomHttp;
        if (ImGui.RadioButton("自定义 HTTP", isCustomHttpMode) && !isCustomHttpMode)
        {
            _configuration.ProxyMode = NetworkProxyMode.CustomHttp;
            _customHttpProxyInput = _configuration.CustomHttpProxyUrl ?? string.Empty;
            if (ConfigurableHttpProxy.TryNormalizeHttpProxyUri(_customHttpProxyInput, out var normalizedUri, out var error))
            {
                _configuration.CustomHttpProxyUrl = normalizedUri!.ToString().TrimEnd('/');
                _customHttpProxyInput = _configuration.CustomHttpProxyUrl;
                _proxyConfigError = null;
            }
            else
            {
                _proxyConfigError = error;
            }

            ApplyProxySettingsChange();
        }

        ImGui.SameLine();

        var isDirectMode = _configuration.ProxyMode == NetworkProxyMode.Direct;
        if (ImGui.RadioButton("直连", isDirectMode) && !isDirectMode)
        {
            _configuration.ProxyMode = NetworkProxyMode.Direct;
            _proxyConfigError = null;
            ApplyProxySettingsChange();
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker(
            $"将忽略卫月本体的代理配置：{Environment.NewLine}" +
            $"- 自动识别：自动跟随 Windows 系统代理{Environment.NewLine}" +
            $"- 自定义 HTTP：使用手动指定的本地 HTTP 代理（如 http://127.0.0.1:7890）{Environment.NewLine}" +
            $"- 直连：忽略系统代理，强制直接连接网络");

        if (_configuration.ProxyMode == NetworkProxyMode.CustomHttp)
        {
            ImGui.SetNextItemWidth(240f);
            var submitted = ImGui.InputTextWithHint(
                "##CustomHttpProxyUrl",
                "http://127.0.0.1:7890",
                ref _customHttpProxyInput,
                256,
                ImGuiInputTextFlags.EnterReturnsTrue);

            ImGui.SameLine();
            if (ImGui.Button("应用") || submitted)
            {
                if (ConfigurableHttpProxy.TryNormalizeHttpProxyUri(_customHttpProxyInput, out var normalizedUri, out var error))
                {
                    var normalizedText = normalizedUri!.ToString().TrimEnd('/');
                    _configuration.CustomHttpProxyUrl = normalizedText;
                    _customHttpProxyInput = normalizedText;
                    _proxyConfigError = null;
                    ApplyProxySettingsChange();
                }
                else
                {
                    _proxyConfigError = error;
                }
            }

            if (!string.IsNullOrEmpty(_proxyConfigError))
            {
                ImGui.TextColored(ImGuiColors.DalamudRed, _proxyConfigError);
            }
            else if (ConfigurableHttpProxy.TryNormalizeHttpProxyUri(_configuration.CustomHttpProxyUrl, out var activeUri, out _))
            {
                ImGui.TextColored(ImGuiColors.HealerGreen, $"当前生效：{activeUri!.ToString().TrimEnd('/')}");
            }
        }

        ImGui.Separator();
    }

    private void ApplyProxySettingsChange()
    {
        _httpCacheService.ClearCache();
        _dnsResolver.ClearCache();
        Save();
        _ = _proxyProvider.CheckProxiesAsync(force: true);
    }

    private void DrawAboutTab()
    {
        using var tab = ImRaii.TabItem("关于插件###FastGithubTab-About");
        if (!tab)
            return;

        ImGui.TextColored(ImGuiColors.DalamudRed, "本插件完全开源免费，从未委托任何人在任何渠道售卖。");
        ImGui.TextColored(ImGuiColors.DalamudRed, "如果你是付费购买的本插件，请立即退款并差评举报。");
        ImGui.Separator();
        ImGui.TextColored(ImGuiColors.HealerGreen, "插件主页：");
        ImGui.TextUnformatted("原始版本");
        ImGui.TextColored(ImGuiColors.TankBlue, "https://github.com/decorwdyun/FuckDalamudCN");
        ImGui.TextUnformatted("当前构建");
        ImGui.TextColored(ImGuiColors.TankBlue, "https://github.com/Shieldhelder/FastDalamudCN");
        ImGui.NewLine();

        ImGui.Separator();

        if (ImGui.Button("打开插件主页")) Util.OpenLink("https://github.com/decorwdyun/FuckDalamudCN");
        ImGui.SameLine();
        if (ImGui.Button("问题反馈")) Util.OpenLink("https://github.com/decorwdyun/DalamudPlugins/issues/new");
        ImGui.SameLine();
        if (ImGui.Button("作者维护的更多插件")) Util.OpenLink("https://github.com/decorwdyun/DalamudPlugins");
    }
}