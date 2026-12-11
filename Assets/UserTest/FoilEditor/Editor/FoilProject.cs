using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 闪膜图案形状
/// </summary>
public enum FoilShape { Circle, Square, Diamond, Triangle, Hexagon, Star, Cross, Crescent, Line, Custom }

/// <summary>
/// 闪膜角度场模式
/// </summary>
public enum FoilAngleMode { Constant, Horizontal, Vertical, Radial, Random, Image }

/// <summary>
/// 在卡片坐标中保存一次绘制
/// </summary>
[Serializable]
public class FoilStroke
{
    public bool engraving; // 是否为刻线
    public bool erase; // 是否擦除
    public bool polygon; // 是否为多边形
    public float size = 0.03f; // 相对画布宽度的画笔大小
    public List<Vector2> points = new List<Vector2>(); // 归一化坐标
}

/// <summary>
/// 单层闪膜参数及绘制数据
/// </summary>
[Serializable]
public class FoilLayer
{
    public string name = "贴膜层"; // 图层名称
    public bool enabled = true; // 图层开关
    public FoilShape shape; // 点阵形状
    public float diameter = 5; // 图形直径
    public float spacingX = 12; // 横向间距
    public float spacingY = 12; // 纵向间距
    public float rowOffset = 0.5f; // 奇数行错位
    public float jitter = 0.1f; // 中心随机偏移
    public float density = 1; // 点位出现概率
    public int seed = 1; // 随机种子
    public float strength = 1; // 反光强度
    public float reflectionIntensity = 1; // 图层反光强度倍率
    public float reflectionSharpness = 1; // 图层反光锐度倍率
    public float rainbowStrength = 1; // 图层彩虹强度倍率
    public FoilAngleMode angleX = FoilAngleMode.Horizontal; // 横向角度模式
    public FoilAngleMode angleY = FoilAngleMode.Vertical; // 纵向角度模式
    public float angleXMin = 0.1f; // 横向角度下限
    public float angleXMax = 0.9f; // 横向角度上限
    public float angleYMin = 0.1f; // 纵向角度下限
    public float angleYMax = 0.9f; // 纵向角度上限
    public bool centerSample = true; // 按图形中心采样
    public Texture2D mask; // 图片蒙版
    public Texture2D angleImageX; // 横向角度图片
    public Texture2D angleImageY; // 纵向角度图片
    public Texture2D channelImage; // 独立通道图
    public List<Vector2> customShape = new List<Vector2> { new Vector2(0, 0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, -0.5f) }; // 自定义图形顶点
    public List<FoilStroke> strokes = new List<FoilStroke>(); // 蒙版和刻线
}

/// <summary>
/// 保存卡牌闪膜编辑工程
/// </summary>
public class FoilProject : ScriptableObject
{
    public int width = 512; // 输出宽度
    public int height = 768; // 输出高度
    public Texture2D card; // 卡牌底图
    public Color cardBackground = new Color(0.12f, 0.16f, 0.28f, 1f); // 卡牌纯色背景
    public float intensity = 1; // 闪膜强度
    public float sharpness = 16; // 反光锐度
    public float rainbow = 0.8f; // 彩虹强度
    public List<FoilLayer> layers = new List<FoilLayer> { new FoilLayer() }; // 图层数据
}
