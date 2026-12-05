using System.Text.Json.Serialization;

namespace Starward.Core.Hypergryph;

public sealed class HypergryphBatchProxyResponse
{
    [JsonPropertyName("proxy_rsps")]
    public List<HypergryphProxyResponse> ProxyResponses { get; set; } = [];
}


public sealed class HypergryphProxyResponse
{
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [JsonPropertyName("get_latest_game_rsp")]
    public HypergryphLatestGame? LatestGame { get; set; }
}


public sealed class HypergryphLatestGame
{
    [JsonPropertyName("action")]
    public int Action { get; set; }

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("pkg")]
    public HypergryphGamePackage? Package { get; set; }
}


public sealed class HypergryphGamePackage
{
    [JsonPropertyName("packs")]
    public List<HypergryphPackagePart> Packs { get; set; } = [];
}


public sealed class HypergryphPackagePart
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = "";

    [JsonPropertyName("package_size")]
    public string PackageSize { get; set; } = "";

    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = "";
}


internal sealed class HypergryphBatchProxyRequest
{
    [JsonPropertyName("proxy_reqs")]
    public List<HypergryphProxyRequest> ProxyRequests { get; set; } = [];

    [JsonPropertyName("seq")]
    public string Sequence { get; set; } = "";
}


internal sealed class HypergryphProxyRequest
{
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "get_latest_game";

    [JsonPropertyName("get_latest_game_req")]
    public HypergryphLatestGameRequest LatestGameRequest { get; set; } = new();
}


internal sealed class HypergryphLatestGameRequest
{
    [JsonPropertyName("appcode")]
    public string AppCode { get; set; } = "";

    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("launcher_appcode")]
    public string LauncherAppCode { get; set; } = "";

    [JsonPropertyName("sub_channel")]
    public string SubChannel { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";
}
