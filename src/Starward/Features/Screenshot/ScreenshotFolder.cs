namespace Starward.Features.Screenshot;

public class ScreenshotFolder
{

    public string Folder { get; set; }

    public bool Default { get; set; }

    public bool InGame { get; set; }

    /// <summary>
    /// 来自 NVIDIA Overlay 图库，跟随设置开关，不能在目录管理中移除。
    /// </summary>
    public bool Nvidia { get; set; }

    public bool CanRemove => !(InGame || Default || Nvidia);


    public ScreenshotFolder(string folder)
    {
        Folder = folder;
    }

}
