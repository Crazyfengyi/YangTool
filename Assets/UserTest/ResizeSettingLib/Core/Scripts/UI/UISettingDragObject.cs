//****************************************
//作者：ChenHua
//邮箱：1184923569@qq.com
//创建时间：2022年08月22日 星期一 15:43:53
//****************************************

using System;
using System.Collections.Generic;
using ResizeSettingLib.Core.Config;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 设置-可拖动对象
/// </summary>
public class UISettingDragObject : MonoBehaviour,IPointerDownHandler,IPointerClickHandler, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    public UnityEvent<UISettingDragObject> onClick = new UnityEvent<UISettingDragObject>();

    [SerializeField]
    private Image m_Icon;
    [SerializeField]
    private Camera m_UICamera;

    public RectTransform RectfTrans;
    
    private Vector2 m_StartPoint;
    private Vector2 m_MouseOffset;
    private RectTransform m_ParentTrans;
    private readonly Vector3[] m_Corners = new Vector3[4];
    private readonly Vector3[] m_LimitCorners = new Vector3[4];
    private readonly Vector2[] m_Polygon = new Vector2[4];
    private readonly Vector2[] m_LimitPolygon = new Vector2[4];
    private List<RectTransform> m_LimitRectTransList;
    private Action<UISettingDragObject> m_UpdateBtnCallback;

    private DragObjectConfigNode m_ConfigNode;
    public DragObjectConfigNode ConfigNode => m_ConfigNode;
    
    private void Awake()
    {
        RectfTrans = transform.GetComponent<RectTransform>();
        m_ParentTrans = transform.parent as RectTransform;
    }

    public void SetConfigData(DragObjectConfigNode configNode)
    {
        m_ConfigNode = configNode;

        RefreshUI();
    }

    public void RefreshUI()
    {
        gameObject.name = m_ConfigNode.name;
        SetAnchor();
        RectfTrans.anchoredPosition = m_ConfigNode.anchorPosition;
        RectfTrans.sizeDelta = new Vector2(m_ConfigNode.size, m_ConfigNode.size);
        m_Icon.sprite = m_ConfigNode.sprite;
    }

    //设置锚点
    private void SetAnchor()
    {
        switch (m_ConfigNode.anchorType)
        {
            case AnchorTypeEnum.LeftDown:
                RectfTrans.anchorMin = new Vector2(0, 0);
                RectfTrans.anchorMax = new Vector2(0, 0);
                break;
            case AnchorTypeEnum.LeftTop:
                RectfTrans.anchorMin = new Vector2(0, 1);
                RectfTrans.anchorMax = new Vector2(0, 1);
                break;
            case AnchorTypeEnum.RightTop:
                RectfTrans.anchorMin = new Vector2(1, 1);
                RectfTrans.anchorMax = new Vector2(1, 1);
                break;
            case AnchorTypeEnum.RightDown:
                RectfTrans.anchorMin = new Vector2(1, 0);
                RectfTrans.anchorMax = new Vector2(1, 0);
                break;
        }
    }

    /// <summary>
    /// 设置禁用区域
    /// </summary>
    /// <param name="list"></param>
    public void SetLimitRectTransList(List<RectTransform> list)
    {
        m_LimitRectTransList = list;
    }

    /// <summary>
    /// 设置更新按钮回调
    /// </summary>
    /// <param name="action"></param>
    public void SetUpdateBtnCallback(Action<UISettingDragObject> action)
    {
        m_UpdateBtnCallback = action;
    }
    
    /// <summary>
    /// 鼠标按下
    /// </summary>
    /// <param name="eventData"></param>
    public void OnPointerDown(PointerEventData eventData)
    {
        Vector2 mousePos = eventData.position;
        Vector2 mouseUIPos = new Vector2();
        if (m_ParentTrans != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(m_ParentTrans, mousePos, eventData.pressEventCamera, out mouseUIPos))
        {
            m_MouseOffset = (Vector2)RectfTrans.localPosition - mouseUIPos;
        }
        onClick.Invoke(this);
    }

    /// <summary>
    /// 拖动过程中
    /// </summary>
    /// <param name="eventData"></param>
    public void OnDrag(PointerEventData eventData)
    {
        Vector2 uiPoint = new Vector2();
        if (m_ParentTrans != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(m_ParentTrans, eventData.position, eventData.pressEventCamera, out uiPoint))
        {
            Vector3 localPosition = RectfTrans.localPosition;
            Vector2 position = uiPoint + m_MouseOffset;
            RectfTrans.localPosition = new Vector3(position.x, position.y, localPosition.z);
            ClampToParent();
            m_ConfigNode.anchorPosition = RectfTrans.anchoredPosition;
            if (IsPlacementValid()) m_StartPoint = RectfTrans.anchoredPosition;
            
            m_UpdateBtnCallback?.Invoke(this);
        }
    }

    /// <summary>
    /// 拖动开始
    /// </summary>
    /// <param name="eventData"></param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        m_StartPoint = RectfTrans.anchoredPosition;
    }

    /// <summary>
    /// 拖动结束
    /// </summary>
    /// <param name="eventData"></param>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!IsPlacementValid())
        {
            RectfTrans.anchoredPosition = m_StartPoint;
            m_ConfigNode.anchorPosition = RectfTrans.anchoredPosition;
            
            m_UpdateBtnCallback?.Invoke(this);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // 选择已在按下时完成 拖动也可以立即显示选中框
    }

    /// <summary>检查按钮是否位于编辑区域内并避开所有限制区域</summary>
    public bool IsPlacementValid()
    {
        if (m_ParentTrans == null) return false;
        RectfTrans.GetWorldCorners(m_Corners);
        Rect bounds = m_ParentTrans.rect;
        for (int i = 0; i < 4; i++)
        {
            m_Polygon[i] = m_ParentTrans.InverseTransformPoint(m_Corners[i]);
            Vector2 point = m_Polygon[i];
            const float tolerance = 0.01f;
            if (point.x < bounds.xMin - tolerance || point.x > bounds.xMax + tolerance ||
                point.y < bounds.yMin - tolerance || point.y > bounds.yMax + tolerance) return false;
        }
        if (m_LimitRectTransList == null) return true;
        foreach (RectTransform rect in m_LimitRectTransList)
        {
            if (rect == null) continue;
            rect.GetWorldCorners(m_LimitCorners);
            for (int i = 0; i < 4; i++) m_LimitPolygon[i] = m_ParentTrans.InverseTransformPoint(m_LimitCorners[i]);
            if (Overlaps(m_Polygon, m_LimitPolygon) && Overlaps(m_LimitPolygon, m_Polygon)) return false;
        }
        return true;
    }

    /// <summary>沿矩形边的法线检查是否存在分离轴</summary>
    private static bool Overlaps(Vector2[] first, Vector2[] second)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector2 edge = first[(i + 1) % 4] - first[i];
            Vector2 axis = new Vector2(-edge.y, edge.x).normalized;
            if (axis.sqrMagnitude < 0.0001f) return false;
            float minA = float.PositiveInfinity, maxA = float.NegativeInfinity;
            float minB = float.PositiveInfinity, maxB = float.NegativeInfinity;
            for (int j = 0; j < 4; j++)
            {
                float a = Vector2.Dot(first[j], axis), b = Vector2.Dot(second[j], axis);
                minA = Mathf.Min(minA, a); maxA = Mathf.Max(maxA, a);
                minB = Mathf.Min(minB, b); maxB = Mathf.Max(maxB, b);
            }
            if (maxA <= minB || maxB <= minA) return false;
        }
        return true;
    }

    /// <summary>将按钮限制在编辑区域内</summary>
    private void ClampToParent()
    {
        RectfTrans.GetWorldCorners(m_Corners);
        Rect bounds = m_ParentTrans.rect;
        float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
        foreach (Vector3 corner in m_Corners)
        {
            Vector3 point = m_ParentTrans.InverseTransformPoint(corner);
            minX = Mathf.Min(minX, point.x); maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y); maxY = Mathf.Max(maxY, point.y);
        }
        float dx = minX < bounds.xMin ? bounds.xMin - minX : maxX > bounds.xMax ? bounds.xMax - maxX : 0;
        float dy = minY < bounds.yMin ? bounds.yMin - minY : maxY > bounds.yMax ? bounds.yMax - maxY : 0;
        RectfTrans.localPosition += new Vector3(dx, dy, 0);
    }
}
