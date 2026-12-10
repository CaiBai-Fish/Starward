using CommunityToolkit.Mvvm.ComponentModel;
using Starward.Features.Background;
using Starward.Features.Codec;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Storage;

namespace Starward.Features.Screenshot;

public partial class ScreenshotItem : ObservableObject
{

    public string Name { get; set; }

    public string FilePath { get; set; }

    /// <summary>
    /// 是否为视频文件（录屏），视频使用播放器打开，不参与图片批处理与像素尺寸读取。
    /// </summary>
    public bool IsVideo { get; }

    public bool IsImage => !IsVideo;

    public string FileName { get; set; }

    public string FileInfo { get; set => SetProperty(ref field, value); }

    public DateTime CreationTime { get; set; }

    public string CreationTimeText { get; set; }

    public string TimeMonthDay { get; set; }


    public ScreenshotItem(string file)
    {
        FilePath = file;
        IsVideo = BackgroundService.FileIsSupportedVideo(file);
        FileName = Path.GetFileName(file);
        Name = Path.GetFileNameWithoutExtension(file);
        if (TryParseCreationTime(Name, out var time))
        {
            CreationTime = time;
        }
        else
        {
            var info = new FileInfo(file);
            CreationTime = info.CreationTime;
            FileInfo = GetFileInfo(info);
            _fileInfoSet = true;
        }
        CreationTimeText = CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
        TimeMonthDay = CreationTime.ToString("yyyy-MM-dd");
    }



    public static bool TryParseCreationTime(string name, out DateTime time)
    {
        // starward
        if (DateTime.TryParseExact(StarwardNameRegex().Match(name).Value, "yyyyMMdd_HHmmssff", null, DateTimeStyles.None, out time))
        {
            return true;
        }
        // genshin zzz
        if (DateTime.TryParseExact(name, "yyyyMMddHHmmss", null, DateTimeStyles.None, out time))
        {
            return true;
        }
        // star rail
        if (name.StartsWith("StarRail_Image_"))
        {
            if (int.TryParse(name["StarRail_Image_".Length..], out int ts))
            {
                time = DateTimeOffset.FromUnixTimeSeconds(ts).LocalDateTime;
                return true;
            }
        }
        // honkai 3rd
        if (DateTime.TryParseExact(name[..Math.Min(19, name.Length)], "yyyy-MM-dd-HH-mm-ss", null, DateTimeStyles.None, out time))
        {
            return true;
        }
        // cloud genshin
        if (name.StartsWith("GenshinlmpactPhoto "))
        {
            return DateTime.TryParseExact(name["GenshinlmpactPhoto ".Length..], "yyyy_MM_dd HH_mm_ss", null, DateTimeStyles.None, out time);
        }
        // nvidia
        if (DateTime.TryParseExact(NvidiaNameRegex().Match(name).Value, "yyyy.MM.dd - HH.mm.ss.ff", null, DateTimeStyles.None, out time))
        {
            return true;
        }
        // xbox
        if (DateTime.TryParseExact(XBoxNameRegex().Match(name).Value, "yyyy_M_d H_mm_ss", null, DateTimeStyles.None, out time))
        {
            return true;
        }

        return false;
    }


    [GeneratedRegex(@"\d{8}_\d{8}")]
    private static partial Regex StarwardNameRegex();


    [GeneratedRegex(@"\d{4}\.\d{2}\.\d{2} - \d{2}\.\d{2}\.\d{2}\.\d+")]
    private static partial Regex NvidiaNameRegex();


    [GeneratedRegex(@"\d{4}_\d{1,2}_\d{1,2} \d{1,2}_\d{2}_\d{2}")]
    private static partial Regex XBoxNameRegex();




    private static string GetFileInfo(FileInfo info)
    {
        const double KB = 1 << 10, MB = 1 << 20;
        string ext = info.Extension.Replace(".", "").ToUpper();
        string size = info.Length >= MB ? $"{info.Length / MB:F2} MB" : $"{info.Length / KB:F2} KB";
        return $"{ext}  {size}".Trim();
    }


    private bool _fileInfoSet = false;

    private bool _updatedPixelSize = false;

    public async void UpdatePixelSize()
    {
        try
        {
            if (_updatedPixelSize)
            {
                return;
            }
            if (!_fileInfoSet)
            {
                var info = new FileInfo(FilePath);
                FileInfo = GetFileInfo(info);
                _fileInfoSet = true;
            }
            if (IsVideo)
            {
                if (await TryUpdateVideoInfoAsync())
                {
                    _updatedPixelSize = true;
                }
                return;
            }
            (uint width, uint height) = await ImageLoader.GetImagePixelSizeAsync(FilePath);
            if (width > 0 && height > 0)
            {
                FileInfo = $"{FileInfo}  {width} x {height}";
                _updatedPixelSize = true;
            }
        }
        catch { }
    }


    private async Task<bool> TryUpdateVideoInfoAsync()
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(FilePath);
            var properties = await file.Properties.GetVideoPropertiesAsync();
            int seconds = (int)properties.Duration.TotalSeconds;
            string duration = TimeSpan.FromSeconds(seconds).ToString(seconds >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
            string pixel = properties.Width > 0 && properties.Height > 0 ? $"  {properties.Width} x {properties.Height}" : "";
            FileInfo = $"{FileInfo}  {duration}{pixel}";
            return true;
        }
        catch
        {
            return false;
        }
    }

}


public class ScreenshotItemGroup : ObservableCollection<ScreenshotItem>
{

    public string Header { get; set; }


    public ScreenshotItemGroup(string header, IEnumerable<ScreenshotItem> list) : base(list)
    {
        Header = header;
    }

    public ScreenshotItemGroup(string header) : base()
    {
        Header = header;
    }

}