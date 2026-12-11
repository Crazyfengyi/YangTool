using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEngine;

/// <summary>
/// 读取 SVG 中的闭合轮廓并转换为图案顶点
/// </summary>
public static class FoilSvgImporter
{
    private static readonly Regex TokenPattern = new Regex(@"[A-Za-z]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?", RegexOptions.Compiled);

    /// <summary>
    /// 读取首个多边形或闭合路径
    /// </summary>
    public static List<Vector2> Load(string filePath)
    {
        var document = new XmlDocument { XmlResolver = null };
        using (var reader = XmlReader.Create(filePath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) document.Load(reader);
        XmlNodeList contours = document.SelectNodes("//*[local-name()='polygon' or local-name()='path']");
        if (contours == null || contours.Count == 0) throw new FormatException("SVG 中没有 polygon 或 path");
        if (contours.Count != 1) throw new FormatException("请将 SVG 简化为单个闭合轮廓后导入");
        XmlNode node = contours[0];
        for (XmlNode parent = node; parent != null; parent = parent.ParentNode)
            if (parent.Attributes?["transform"] != null) throw new FormatException("请先将 SVG 的 transform 转换为路径坐标");
        var vertices = node.LocalName == "polygon" ? ParsePolygon(node.Attributes?["points"]?.Value) : ParsePath(node.Attributes?["d"]?.Value);
        if (vertices.Count < 3) throw new FormatException("轮廓至少需要三个顶点");
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (Vector2 v in vertices) { minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x); minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y); }
        float size = Mathf.Max(maxX - minX, maxY - minY);
        if (size <= 0) throw new FormatException("轮廓尺寸无效");
        for (int i = 0; i < vertices.Count; i++) vertices[i] = new Vector2((vertices[i].x - (minX + maxX) * 0.5f) / size, -(vertices[i].y - (minY + maxY) * 0.5f) / size);
        return vertices;
    }

    /// <summary>
    /// 解析 SVG 多边形
    /// </summary>
    private static List<Vector2> ParsePolygon(string text)
    {
        List<string> tokens = Tokens(text);
        if (tokens.Count % 2 != 0) throw new FormatException("polygon 顶点数量无效");
        var points = new List<Vector2>();
        int index = 0;
        while (index < tokens.Count) points.Add(ReadPoint(tokens, ref index));
        return points;
    }

    /// <summary>
    /// 解析单个闭合路径并采样贝塞尔曲线
    /// </summary>
    private static List<Vector2> ParsePath(string text)
    {
        List<string> tokens = Tokens(text);
        var points = new List<Vector2>();
        int index = 0;
        char command = '\0';
        char previous = '\0';
        Vector2 position = Vector2.zero, start = Vector2.zero, control = Vector2.zero;
        bool closed = false;
        while (index < tokens.Count)
        {
            if (IsCommand(tokens[index])) command = tokens[index++][0];
            if (command == '\0') throw new FormatException("路径缺少命令");
            bool relative = char.IsLower(command);
            char kind = char.ToUpperInvariant(command);
            if (kind == 'Z')
            {
                closed = true;
                if (index != tokens.Count) throw new FormatException("请将 SVG 导出为单个闭合路径");
                break;
            }
            Vector2 origin = position;
            switch (kind)
            {
                case 'M':
                    if (points.Count != 0) throw new FormatException("请将 SVG 导出为单个闭合路径");
                    position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    start = position; points.Add(position); command = relative ? 'l' : 'L'; break;
                case 'L': position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero); points.Add(position); break;
                case 'H': position.x = ReadNumber(tokens, ref index) + (relative ? origin.x : 0); points.Add(position); break;
                case 'V': position.y = ReadNumber(tokens, ref index) + (relative ? origin.y : 0); points.Add(position); break;
                case 'C':
                {
                    Vector2 c1 = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    Vector2 c2 = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    AddCubic(points, origin, c1, c2, position); control = c2; break;
                }
                case 'S':
                {
                    Vector2 c1 = previous == 'C' || previous == 'S' ? origin * 2 - control : origin;
                    Vector2 c2 = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    AddCubic(points, origin, c1, c2, position); control = c2; break;
                }
                case 'Q':
                {
                    Vector2 c = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    AddQuadratic(points, origin, c, position); control = c; break;
                }
                case 'T':
                {
                    Vector2 c = previous == 'Q' || previous == 'T' ? origin * 2 - control : origin;
                    position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    AddQuadratic(points, origin, c, position); control = c; break;
                }
                case 'A':
                {
                    float radiusX = ReadNumber(tokens, ref index);
                    float radiusY = ReadNumber(tokens, ref index);
                    float rotation = ReadNumber(tokens, ref index);
                    float largeArc = ReadNumber(tokens, ref index);
                    float sweep = ReadNumber(tokens, ref index);
                    if ((largeArc != 0 && largeArc != 1) || (sweep != 0 && sweep != 1)) throw new FormatException("SVG 圆弧标记必须为 0 或 1");
                    position = ReadPoint(tokens, ref index) + (relative ? origin : Vector2.zero);
                    AddArc(points, origin, position, radiusX, radiusY, rotation, largeArc == 1, sweep == 1);
                    break;
                }
                default: throw new FormatException("不支持 SVG 路径命令 " + command);
            }
            previous = kind;
        }
        if (!closed) throw new FormatException("SVG 路径必须闭合");
        if (points.Count > 1 && Vector2.Distance(points[points.Count - 1], start) < 0.00001f) points.RemoveAt(points.Count - 1);
        return points;
    }

    /// <summary>
    /// 将 SVG 椭圆弧转换为轮廓采样点
    /// </summary>
    private static void AddArc(List<Vector2> points, Vector2 start, Vector2 end, float radiusX, float radiusY, float rotation, bool largeArc, bool sweep)
    {
        float rx = Mathf.Abs(radiusX), ry = Mathf.Abs(radiusY);
        if (rx < 0.00001f || ry < 0.00001f) { points.Add(end); return; }
        if ((start - end).sqrMagnitude < 1e-12f) return;
        float angle = rotation * Mathf.Deg2Rad;
        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
        Vector2 half = (start - end) * 0.5f;
        float x = cos * half.x + sin * half.y;
        float y = -sin * half.x + cos * half.y;
        float scale = x * x / (rx * rx) + y * y / (ry * ry);
        if (scale > 1) { float factor = Mathf.Sqrt(scale); rx *= factor; ry *= factor; }
        float rx2 = rx * rx, ry2 = ry * ry;
        float factor2 = Mathf.Sqrt(Mathf.Max(0, (rx2 * ry2 - rx2 * y * y - ry2 * x * x) / (rx2 * y * y + ry2 * x * x)));
        if (largeArc == sweep) factor2 = -factor2;
        float cx = factor2 * rx * y / ry;
        float cy = -factor2 * ry * x / rx;
        Vector2 midpoint = (start + end) * 0.5f;
        Vector2 center = new Vector2(cos * cx - sin * cy, sin * cx + cos * cy) + midpoint;
        Vector2 first = new Vector2((x - cx) / rx, (y - cy) / ry);
        Vector2 last = new Vector2((-x - cx) / rx, (-y - cy) / ry);
        float begin = Mathf.Atan2(first.y, first.x);
        float delta = Mathf.Atan2(first.x * last.y - first.y * last.x, Vector2.Dot(first, last));
        if (!sweep && delta > 0) delta -= Mathf.PI * 2;
        if (sweep && delta < 0) delta += Mathf.PI * 2;
        int segments = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(delta) / (Mathf.PI / 16)));
        for (int i = 1; i <= segments; i++)
        {
            float step = begin + delta * i / segments;
            float px = rx * Mathf.Cos(step), py = ry * Mathf.Sin(step);
            points.Add(center + new Vector2(cos * px - sin * py, sin * px + cos * py));
        }
        points[points.Count - 1] = end;
    }

    /// <summary>
    /// 对三次贝塞尔曲线进行采样
    /// </summary>
    private static void AddCubic(List<Vector2> points, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        for (int i = 1; i <= 12; i++) { float t = i / 12f, s = 1 - t; points.Add(s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d); }
    }

    /// <summary>
    /// 对二次贝塞尔曲线进行采样
    /// </summary>
    private static void AddQuadratic(List<Vector2> points, Vector2 a, Vector2 b, Vector2 c)
    {
        for (int i = 1; i <= 12; i++) { float t = i / 12f, s = 1 - t; points.Add(s * s * a + 2 * s * t * b + t * t * c); }
    }

    /// <summary>
    /// 提取路径命令和数值并检查无效字符
    /// </summary>
    private static List<string> Tokens(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new FormatException("SVG 路径为空");
        var tokens = new List<string>();
        int position = 0;
        foreach (Match match in TokenPattern.Matches(text))
        {
            if (!string.IsNullOrWhiteSpace(text.Substring(position, match.Index - position).Replace(",", ""))) throw new FormatException("SVG 路径包含无效字符");
            tokens.Add(match.Value); position = match.Index + match.Length;
        }
        if (!string.IsNullOrWhiteSpace(text.Substring(position).Replace(",", ""))) throw new FormatException("SVG 路径包含无效字符");
        return tokens;
    }

    /// <summary>
    /// 判断路径标记是否为命令
    /// </summary>
    private static bool IsCommand(string token) { return token.Length == 1 && char.IsLetter(token[0]); }

    /// <summary>
    /// 读取坐标
    /// </summary>
    private static Vector2 ReadPoint(List<string> tokens, ref int index) { return new Vector2(ReadNumber(tokens, ref index), ReadNumber(tokens, ref index)); }

    /// <summary>
    /// 读取路径数值
    /// </summary>
    private static float ReadNumber(List<string> tokens, ref int index)
    {
        if (index >= tokens.Count || IsCommand(tokens[index])) throw new FormatException("SVG 路径参数不完整");
        float value = float.Parse(tokens[index++], CultureInfo.InvariantCulture);
        if (float.IsNaN(value) || float.IsInfinity(value)) throw new FormatException("SVG 数值无效");
        return value;
    }
}
