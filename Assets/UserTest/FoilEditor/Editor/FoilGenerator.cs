using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 根据工程数据生成闪膜通道图
/// </summary>
public static class FoilGenerator
{
    /// <summary>
    /// 为每个启用的图层分别生成纹理切片与反光参数
    /// </summary>
    public static int CreateLayerTextures(FoilProject project, out Texture2DArray textures, out Texture2D settings)
    {
        if (!SystemInfo.supports2DArrayTextures) throw new NotSupportedException("当前设备不支持纹理数组");
        int count = project.layers.FindAll(layer => layer.enabled).Count;
        if (count > SystemInfo.maxTextureArraySlices) throw new InvalidOperationException("启用图层数量超过设备支持的纹理数组切片数量");
        int width = Mathf.Clamp(project.width, 16, 2048);
        int height = Mathf.Clamp(project.height, 16, 2048);
        textures = null;
        settings = null;
        try
        {
            textures = new Texture2DArray(width, height, Mathf.Max(1, count), TextureFormat.RGBA32, false, true)
            {
                name = "Foil Layers",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            settings = new Texture2D(Mathf.Max(1, count), 1, TextureFormat.RGBAHalf, false, true)
            {
                name = "Foil Layer Settings",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            int slice = 0;
            for (int i = 0; i < project.layers.Count; i++)
            {
                FoilLayer layer = project.layers[i];
                if (!layer.enabled) continue;
                Texture2D channel = Generate(project, i);
                try { textures.SetPixels(channel.GetPixels(), slice); }
                finally { UnityEngine.Object.DestroyImmediate(channel); }
                settings.SetPixel(slice, 0, new Color(Mathf.Max(0, layer.reflectionIntensity), Mathf.Max(0, layer.reflectionSharpness), Mathf.Max(0, layer.rainbowStrength), 1));
                slice++;
            }
            textures.Apply(false, false);
            settings.Apply(false, false);
            return count;
        }
        catch
        {
            if (textures != null) UnityEngine.Object.DestroyImmediate(textures);
            if (settings != null) UnityEngine.Object.DestroyImmediate(settings);
            textures = null;
            settings = null;
            throw;
        }
    }

    /// <summary>
    /// 生成合成图或指定图层的通道图
    /// </summary>
    public static Texture2D Generate(FoilProject project, int selectedLayer = -1)
    {
        int width = Mathf.Clamp(project.width, 16, 2048);
        int height = Mathf.Clamp(project.height, 16, 2048);
        var result = new Color[width * height];
        for (int i = 0; i < result.Length; i++) result[i] = new Color(0, 0.5f, 0.5f, 1);
        for (int layerIndex = 0; layerIndex < project.layers.Count; layerIndex++)
        {
            FoilLayer layer = project.layers[layerIndex];
            if ((selectedLayer >= 0 && selectedLayer != layerIndex) || (selectedLayer < 0 && !layer.enabled)) continue;
            Color[] mask = ReadTexture(layer.mask, width, height);
            Color[] image = ReadTexture(layer.channelImage, width, height);
            Color[] xImage = ReadTexture(layer.angleImageX, width, height);
            Color[] yImage = ReadTexture(layer.angleImageY, width, height);
            float[] paintedMask = new float[result.Length];
            float[] engraving = new float[result.Length];
            for (int i = 0; i < paintedMask.Length; i++) paintedMask[i] = 1;
            foreach (FoilStroke stroke in layer.strokes) RasterStroke(stroke, stroke.engraving ? engraving : paintedMask, width, height);
            float spacingX = Mathf.Max(1, layer.spacingX);
            float spacingY = Mathf.Max(1, layer.spacingY);
            float diameter = Mathf.Max(0.1f, layer.diameter);
            for (int y = 0; y < height; y++)
            {
                int row = Mathf.RoundToInt((y + 0.5f) / spacingY);
                float offset = (row & 1) == 0 ? 0 : layer.rowOffset * spacingX;
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    int column = Mathf.RoundToInt((x + 0.5f - offset) / spacingX);
                    float random = Hash(column, row, layer.seed);
                    float centerX = column * spacingX + offset + (Hash(column, row, layer.seed + 1) - 0.5f) * layer.jitter * spacingX;
                    float centerY = row * spacingY + (Hash(column, row, layer.seed + 2) - 0.5f) * layer.jitter * spacingY;
                    Vector2 point = new Vector2((x + 0.5f - centerX) / diameter, (y + 0.5f - centerY) / diameter);
                    float r = image != null ? image[index].r : (random <= layer.density && Contains(layer.shape, point, layer.customShape) ? layer.strength : 0);
                    float u = layer.centerSample ? centerX / width : (x + 0.5f) / width;
                    float v = layer.centerSample ? centerY / height : (y + 0.5f) / height;
                    float g = image != null ? image[index].g : Angle(layer.angleX, u, v, random, layer.angleXMin, layer.angleXMax, xImage, width, height);
                    float b = image != null ? image[index].b : Angle(layer.angleY, u, v, random, layer.angleYMin, layer.angleYMax, yImage, width, height);
                    float maskValue = paintedMask[index] * (mask == null ? 1 : mask[index].grayscale * mask[index].a);
                    r = Mathf.Clamp01(Mathf.Max(r, engraving[index]) * maskValue);
                    if (r <= 0) continue;
                    Color previous = result[index];
                    result[index] = selectedLayer >= 0
                        ? new Color(r, g, b, 1)
                        : new Color(Mathf.Max(previous.r, r), Mathf.Lerp(previous.g, g, r), Mathf.Lerp(previous.b, b, r), 1);
                }
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true) { name = "Foil RGB", wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(result);
        texture.Apply();
        return texture;
    }

    /// <summary>
    /// 将贴图转换为指定尺寸的可读像素
    /// </summary>
    public static Color[] ReadTexture(Texture2D source, int width, int height)
    {
        if (source == null) return null;
        Texture2D raw = null;
        string path = AssetDatabase.GetAssetPath(source);
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if ((extension == ".png" || extension == ".jpg" || extension == ".jpeg") && File.Exists(path))
        {
            raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!raw.LoadImage(File.ReadAllBytes(path))) { UnityEngine.Object.DestroyImmediate(raw); raw = null; }
        }
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Texture2D copy = null;
        try
        {
            Graphics.Blit(raw != null ? raw : source, target);
            RenderTexture.active = target;
            copy = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            copy.Apply();
            return copy.GetPixels();
        }
        finally
        {
            if (copy != null) UnityEngine.Object.DestroyImmediate(copy);
            if (raw != null) UnityEngine.Object.DestroyImmediate(raw);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    /// <summary>
    /// 生成稳定随机值
    /// </summary>
    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            n = (n ^ (n >> 13)) * 1274126177u;
            return (n ^ (n >> 16)) / (float)uint.MaxValue;
        }
    }

    /// <summary>
    /// 计算指定点是否在图案内部
    /// </summary>
    private static bool Contains(FoilShape shape, Vector2 p, List<Vector2> custom)
    {
        float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y);
        switch (shape)
        {
            case FoilShape.Circle: return p.sqrMagnitude <= 0.25f;
            case FoilShape.Square: return Mathf.Max(x, y) <= 0.5f;
            case FoilShape.Diamond: return x + y <= 0.5f;
            case FoilShape.Triangle: return p.y >= -0.5f && p.y <= 0.5f && x <= (0.5f - p.y) * 0.5f;
            case FoilShape.Hexagon: return x <= 0.5f && y <= 0.433f && 0.866f * x + 0.5f * y <= 0.433f;
            case FoilShape.Star: return p.magnitude <= 0.24f + 0.26f * Mathf.Pow(Mathf.Abs(Mathf.Cos(Mathf.Atan2(p.y, p.x) * 2.5f)), 3);
            case FoilShape.Cross: return (x <= 0.14f && y <= 0.5f) || (y <= 0.14f && x <= 0.5f);
            case FoilShape.Crescent: return p.sqrMagnitude <= 0.25f && (p - new Vector2(0.22f, 0.12f)).sqrMagnitude >= 0.16f;
            case FoilShape.Line: return x <= 0.5f && y <= 0.1f;
            case FoilShape.Custom: return x <= 0.5f && y <= 0.5f && InsidePolygon(p, custom);
            default: return false;
        }
    }

    /// <summary>
    /// 计算角度通道
    /// </summary>
    private static float Angle(FoilAngleMode mode, float u, float v, float random, float min, float max, Color[] image, int width, int height)
    {
        float value;
        switch (mode)
        {
            case FoilAngleMode.Horizontal: value = u; break;
            case FoilAngleMode.Vertical: value = v; break;
            case FoilAngleMode.Radial: value = Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 1.4142f); break;
            case FoilAngleMode.Random: value = random; break;
            case FoilAngleMode.Image:
                int x = Mathf.Clamp((int)(u * width), 0, width - 1);
                int y = Mathf.Clamp((int)(v * height), 0, height - 1);
                value = image == null ? 0.5f : image[y * width + x].grayscale;
                break;
            default: value = 0.5f; break;
        }
        return Mathf.Clamp01(Mathf.Lerp(min, max, Mathf.Clamp01(value)));
    }

    /// <summary>
    /// 将路径绘制到灰度数组
    /// </summary>
    public static void RasterStroke(FoilStroke stroke, float[] pixels, int width, int height)
    {
        if (stroke.points.Count == 0) return;
        float value = stroke.engraving ? (stroke.erase ? 0 : 1) : (stroke.erase ? 1 : 0);
        if (stroke.polygon && stroke.points.Count >= 3)
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (InsidePolygon(new Vector2((x + 0.5f) / width, (y + 0.5f) / height), stroke.points)) pixels[y * width + x] = value;
            return;
        }
        float radius = Mathf.Max(1, stroke.size * width * 0.5f);
        for (int i = 0; i < stroke.points.Count; i++)
        {
            Vector2 from = i == 0 ? stroke.points[i] : stroke.points[i - 1];
            Vector2 to = stroke.points[i];
            float length = Vector2.Distance(Vector2.Scale(from, new Vector2(width, height)), Vector2.Scale(to, new Vector2(width, height)));
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Max(1, radius * 0.5f)));
            for (int step = 0; step <= steps; step++)
            {
                Vector2 point = Vector2.Lerp(from, to, step / (float)steps);
                int cx = Mathf.RoundToInt(point.x * width), cy = Mathf.RoundToInt(point.y * height);
                int r = Mathf.CeilToInt(radius);
                for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(height - 1, cy + r); y++)
                    for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(width - 1, cx + r); x++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius) pixels[y * width + x] = value;
            }
        }
    }

    /// <summary>
    /// 判断点是否位于闭合多边形中
    /// </summary>
    private static bool InsidePolygon(Vector2 p, List<Vector2> points)
    {
        if (points == null || points.Count < 3) return false;
        bool inside = false;
        for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
        {
            Vector2 a = points[i], b = points[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside;
    }
}
