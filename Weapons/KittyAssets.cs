using System.IO;
using System.Reflection;
using UnityEngine;

namespace CupheadEasyMod.Weapons;

/// <summary>
/// 懒加载插件目录下 assets/*.png 为复古猫猫炮 Sprite，遵守 Cuphead 近像素级的世界坐标比例。
/// </summary>
internal static class KittyAssets
{
    private static bool loaded;

    public static Sprite KittyHead { get; private set; }
    public static Sprite KittyPaw { get; private set; }
    public static Sprite KittyEx { get; private set; }
    public static Sprite KittyHeart { get; private set; }

    /// <summary>
    /// 首次发射猫猫炮时从磁盘加载贴图，确保缺失资源会输出明确错误日志而不静默回退。
    /// </summary>
    public static void EnsureLoaded()
    {
        if (loaded)
        {
            return;
        }

        loaded = true;
        string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string assetDir = Path.Combine(dllDir ?? string.Empty, "assets");

        // Cuphead 世界坐标系接近 1280x720 像素（如 Y_POS=20f），pixelsPerUnit 必须为 2~4 才符合屏幕尺寸。
        KittyHead = LoadSprite(Path.Combine(assetDir, "kitty_head.png"), 2.4f);
        KittyPaw = LoadSprite(Path.Combine(assetDir, "kitty_paw.png"), 2.6f);
        KittyEx = LoadSprite(Path.Combine(assetDir, "kitty_ex.png"), 1.9f);
        KittyHeart = LoadSprite(Path.Combine(assetDir, "kitty_heart.png"), 4.0f);

        Plugin.Log?.LogInfo(
            $"KittyAssets loaded from {assetDir} " +
            $"(Head={KittyHead != null}, Paw={KittyPaw != null}, Ex={KittyEx != null}, Heart={KittyHeart != null})");
    }

    private static Sprite LoadSprite(string fullPath, float pixelsPerUnit)
    {
        if (!File.Exists(fullPath))
        {
            Plugin.Log?.LogError($"Missing kitty asset: {fullPath}");
            return null;
        }

        byte[] raw = File.ReadAllBytes(fullPath);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tex, raw))
        {
            Plugin.Log?.LogError($"Failed to decode PNG asset: {fullPath}");
            Object.Destroy(tex);
            return null;
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var rect = new Rect(0f, 0f, tex.width, tex.height);
        return Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }
}
