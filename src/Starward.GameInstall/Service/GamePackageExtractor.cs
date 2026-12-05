using SharpSevenZip;

namespace Starward.GameInstall.Service;

/// <summary>
/// 分卷包解压。使用 SharpSevenZip（随 NuGet 分发的 7z.dll），不依赖系统安装的 7-Zip。
/// 多个分片先通过 <see cref="FileCombinedStream"/> 合并成一个流再解压。
/// </summary>
public static class GamePackageExtractor
{

    /// <summary>
    /// 解压分卷包到目标目录。
    /// </summary>
    /// <param name="files">分片文件路径，按顺序排列。</param>
    /// <param name="installPath">解压目标目录。</param>
    /// <param name="progress">解压进度回调，参数为 0-100 的百分比。</param>
    public static void Extract(string[] files, string installPath, Action<double>? progress = null)
    {
        if (files.Length == 0)
        {
            throw new ArgumentException("No package files.", nameof(files));
        }
        Directory.CreateDirectory(installPath);
        using FileCombinedStream stream = new(files);
        using SharpSevenZipExtractor archive = new(stream, leaveOpen: true);
        if (progress is not null)
        {
            archive.Extracting += (_, e) => progress(e.PercentDone);
        }
        archive.ExtractArchive(installPath);
    }

}
