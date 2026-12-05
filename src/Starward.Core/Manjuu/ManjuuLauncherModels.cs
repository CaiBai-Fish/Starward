using System.Text.Json.Serialization;

namespace Starward.Core.Manjuu;

public sealed class ManjuuResponse<T>
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public T? Data { get; set; }
}


public sealed class ManjuuGameInfo
{
    [JsonPropertyName("released")]
    public ManjuuGameVersion? Released { get; set; }
}


public sealed class ManjuuGameVersion
{
    [JsonPropertyName("gameId")]
    public int GameId { get; set; }

    [JsonPropertyName("gameName")]
    public string GameName { get; set; } = "";

    [JsonPropertyName("gameFolderName")]
    public string GameFolderName { get; set; } = "";

    [JsonPropertyName("versionCode")]
    public string VersionCode { get; set; } = "";

    [JsonPropertyName("versionName")]
    public string VersionName { get; set; } = "";

    [JsonPropertyName("launchEntry")]
    public string LaunchEntry { get; set; } = "";

    [JsonPropertyName("packageSize")]
    public long PackageSize { get; set; }

    [JsonPropertyName("packageInstallSize")]
    public long PackageInstallSize { get; set; }
}


public sealed class ManjuuLauncherContent
{
    [JsonPropertyName("mediaContentMap")]
    public Dictionary<string, List<ManjuuMediaItem>> MediaContentMap { get; set; } = [];

    [JsonPropertyName("txtContentMap")]
    public Dictionary<string, List<ManjuuTextItem>> TxtContentMap { get; set; } = [];
}


public sealed class ManjuuTextItem
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("linkUrl")]
    public string? LinkUrl { get; set; }

    [JsonPropertyName("publishDate")]
    public string? PublishDate { get; set; }

    [JsonPropertyName("sort")]
    public int Sort { get; set; }
}


public sealed class ManjuuMediaItem
{
    [JsonPropertyName("image")]
    public string? Image { get; set; }

    [JsonPropertyName("video")]
    public string? Video { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("linkUrl")]
    public string? LinkUrl { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("sort")]
    public int Sort { get; set; }
}
