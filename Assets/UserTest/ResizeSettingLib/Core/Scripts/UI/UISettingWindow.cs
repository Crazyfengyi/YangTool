//****************************************
//作者：ChenHua
//邮箱：1184923569@qq.com
//创建时间：2022年08月22日 星期一 11:54:19
//****************************************

using System;
using System.Collections.Generic;
using ResizeSettingLib.Core.Config;
using ResizeSettingLib.Core.UI;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// 设置界面
/// </summary>
public class UISettingWindow:MonoBehaviour
{
    #region UI元素

    [SerializeField]
    private UISettingDragObject m_DragObjectPrefab;
    [SerializeField]
    private Transform m_DragObjectContainer;

    [SerializeField]
    private UISettingLimitAreaObject m_LimitAreaObjectPrefab;
    [SerializeField]
    private Transform m_LimitAreaContainer;
    
    [SerializeField]
    private RectTransform m_SelectCover;
    
    [SerializeField]
    private Button m_BtnMinus;
    [SerializeField]
    private Button m_BtnPlus;
    
    [SerializeField]
    private Button m_BtnRevert;
    [SerializeField]
    private Button m_BtnCancel;
    [SerializeField]
    private Button m_BtnSave;
    
    #endregion

    //拖动对象列表
    private List<UISettingDragObject> m_DragObjectList = new List<UISettingDragObject>();
    //限制区域对象列表
    private List<UISettingLimitAreaObject> m_LimitAreaList = new List<UISettingLimitAreaObject>();
    
    private RectTransform m_SelectTransform;
    private UISettingDragObject m_SelectDragObject;
    private ResizeConfigData m_CurResizeConfigData;
    private ResizeConfigData m_SrcResizeConfigData;

    private Action<ResizeConfigData> m_OnSaveAction;
    
    /// <summary>
    /// 绑定回调
    /// </summary>
    public void BindCallback(Action<ResizeConfigData> saveAction)
    {
        m_OnSaveAction = saveAction;
    }
    
    /// <summary>
    /// 打开界面
    /// </summary>
    /// <param name="resizeConfigData">配置数据</param>
    public void Open(ResizeConfigData resizeConfigData)
    {
        if (resizeConfigData == null || m_DragObjectPrefab == null || m_DragObjectContainer == null ||
            m_LimitAreaObjectPrefab == null || m_LimitAreaContainer == null || m_SelectCover == null ||
            m_BtnMinus == null || m_BtnPlus == null || m_BtnRevert == null || m_BtnCancel == null || m_BtnSave == null)
        {
            Debug.LogError("布局设置打开失败 配置或界面引用为空", this);
            return;
        }
        if (resizeConfigData.buttonConfigNodes == null || resizeConfigData.limitAreaConfigNodes == null)
            Debug.LogWarning("布局设置包含空集合 将按空列表处理", this);
        m_SrcResizeConfigData = resizeConfigData.CopySelf();
        m_CurResizeConfigData = m_SrcResizeConfigData.CopySelf();

        RemoveEventListeners();
        gameObject.SetActive(true);
        AddEventListeners();
        RefreshUI();
    }

    /// <summary>移除本窗口注册的按钮监听</summary>
    private void RemoveEventListeners()
    {
        if (m_BtnMinus != null) m_BtnMinus.onClick.RemoveListener(OnBtnMinusClick);
        if (m_BtnPlus != null) m_BtnPlus.onClick.RemoveListener(OnBtnPlusClick);
        if (m_BtnRevert != null) m_BtnRevert.onClick.RemoveListener(OnBtnRevertClick);
        if (m_BtnCancel != null) m_BtnCancel.onClick.RemoveListener(OnBtnCancelClick);
        if (m_BtnSave != null) m_BtnSave.onClick.RemoveListener(OnBtnSaveClick);
    }

    /// <summary>关闭时释放窗口监听与选择状态</summary>
    private void OnDisable()
    {
        RemoveEventListeners();
        if (m_SelectCover != null) ClearSelectItems();
    }

    private void AddEventListeners()
    {
        m_BtnMinus.onClick.AddListener(OnBtnMinusClick);
        m_BtnPlus.onClick.AddListener(OnBtnPlusClick);
        m_BtnRevert.onClick.AddListener(OnBtnRevertClick);
        m_BtnCancel.onClick.AddListener(OnBtnCancelClick);
        m_BtnSave.onClick.AddListener(OnBtnSaveClick);
    }

    private void RefreshUI()
    {
        ClearSelectItems();
        SpawnItems();
        SetLimitRelation();
        BindCallback();
    }

    private void ClearSelectItems()
    {
        m_SelectCover.gameObject.SetActive(false);
        m_SelectTransform = null;
        m_SelectDragObject = null;
    }

    //绑定回调
    private void BindCallback()
    {
        foreach (UISettingDragObject dragObject in m_DragObjectList)
        {
            dragObject.SetUpdateBtnCallback(OnDragObjectUpdate);
            dragObject.onClick.AddListener(OnDragObjectClick);
        }
    }

    //选择回调
    private void OnDragObjectClick(UISettingDragObject dragObject)
    {
        UpdateSelectCoverUI(dragObject);
    }

    private void OnDragObjectUpdate(UISettingDragObject dragObject)
    {
        UpdateSelectCoverUI(dragObject);
    }

    //设置限制关系
    private void SetLimitRelation()
    {
        foreach (UISettingDragObject dragObject in m_DragObjectList)
        {
            int id = dragObject.ConfigNode.id;
            List<RectTransform> limitAreas = new List<RectTransform>();
            foreach (UISettingLimitAreaObject limitAreaObject in m_LimitAreaList)
            {
                if (limitAreaObject.ConfigNode.limitIds != null && limitAreaObject.ConfigNode.limitIds.Contains(id))
                {
                    limitAreas.Add(limitAreaObject.transform as RectTransform);
                }
            }
            
            //设置拖动对象的限制区域
            dragObject.SetLimitRectTransList(limitAreas);
        }
    }

    //根据配置生成ui元素对象
    private void SpawnItems()
    {
        SpawnButtonDragObjects();
        SpawnLimitAreaObjects();
    }

    //生成限制区域
    private void SpawnLimitAreaObjects()
    {
        foreach (UISettingLimitAreaObject item in m_LimitAreaList)
            if (item != null) RemoveGeneratedItem(item.gameObject);
        m_LimitAreaList.Clear();

        foreach (LimitAreaConfigNode configNode in m_CurResizeConfigData.limitAreaConfigNodes)
        {
            if (configNode == null) { Debug.LogWarning("跳过空的限制区域配置", this); continue; }
            if (!IsUnitRange(configNode.limitX.xMin, configNode.limitX.xMax) ||
                !IsUnitRange(configNode.limitY.yMin, configNode.limitY.yMax))
            { Debug.LogWarning($"跳过无效的限制区域 ID {configNode.id}", this); continue; }
            if (configNode.limitIds == null) Debug.LogWarning($"限制区域 ID {configNode.id} 没有配置限制对象", this);
            UISettingLimitAreaObject limitAreaObject = Instantiate(m_LimitAreaObjectPrefab,m_LimitAreaContainer);
            limitAreaObject.gameObject.SetActive(true);
            m_LimitAreaList.Add(limitAreaObject);
            
            limitAreaObject.SetConfigData(configNode);
        }
    }

    /// <summary>检查区域的归一化边界</summary>
    private static bool IsUnitRange(float min, float max)
    {
        return !float.IsNaN(min) && !float.IsNaN(max) && min >= 0 && max <= 1 && min < max;
    }

    //生成拖动对象
    private void SpawnButtonDragObjects()
    {
        foreach (UISettingDragObject item in m_DragObjectList)
            if (item != null) RemoveGeneratedItem(item.gameObject);
        m_DragObjectList.Clear();

        foreach (KeyValuePair<int, DragObjectConfigNode> entry in m_CurResizeConfigData.buttonConfigNodes)
        {
            DragObjectConfigNode configNode = entry.Value;
            if (configNode == null || configNode.id != entry.Key || !Enum.IsDefined(typeof(AnchorTypeEnum), configNode.anchorType) ||
                float.IsNaN(configNode.sizeMin) || float.IsInfinity(configNode.sizeMin) ||
                float.IsNaN(configNode.sizeMax) || float.IsInfinity(configNode.sizeMax) ||
                float.IsNaN(configNode.size) || float.IsInfinity(configNode.size) ||
                float.IsNaN(configNode.sizeStep) || float.IsInfinity(configNode.sizeStep) ||
                float.IsNaN(configNode.anchorPosition.x) || float.IsInfinity(configNode.anchorPosition.x) ||
                float.IsNaN(configNode.anchorPosition.y) || float.IsInfinity(configNode.anchorPosition.y) ||
                configNode.sizeMin <= 0 || configNode.sizeMax < configNode.sizeMin || configNode.sizeStep <= 0 ||
                configNode.size < configNode.sizeMin || configNode.size > configNode.sizeMax)
            { Debug.LogWarning($"跳过无效的按钮配置 ID {entry.Key}", this); continue; }
            UISettingDragObject dragObject = Instantiate(m_DragObjectPrefab,m_DragObjectContainer);
            dragObject.gameObject.SetActive(true);
            m_DragObjectList.Add(dragObject);
            
            dragObject.SetConfigData(configNode);
        }
    }

    /// <summary>
    /// 清理本窗口生成的元素
    /// </summary>
    private void RemoveGeneratedItem(GameObject item)
    {
        item.SetActive(false);
        item.transform.SetParent(null, false);
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }

    //更新选中覆盖UI
    private void UpdateSelectCoverUI(UISettingDragObject dragObject)
    {
        if (dragObject == null) return;
        m_SelectCover.gameObject.SetActive(true);
        m_SelectDragObject = dragObject;
        m_SelectTransform = dragObject.GetComponent<RectTransform>();
        var sizeDelta = m_SelectTransform.sizeDelta;
        m_SelectCover.sizeDelta = new Vector2(sizeDelta.x, sizeDelta.y);
        m_SelectCover.pivot = m_SelectTransform.pivot;
        m_SelectCover.position = m_SelectTransform.position;
        m_SelectCover.rotation = m_SelectTransform.rotation;
        Vector3 scale = m_SelectTransform.lossyScale;
        Vector3 parentScale = m_SelectCover.parent.lossyScale;
        m_SelectCover.localScale = new Vector3(parentScale.x != 0 ? scale.x / parentScale.x : 1,
            parentScale.y != 0 ? scale.y / parentScale.y : 1, 1);
        
        //显示加减号
        m_BtnMinus.gameObject.SetActive(m_SelectCover.sizeDelta.x > dragObject.ConfigNode.sizeMin);
        m_BtnPlus.gameObject.SetActive(m_SelectCover.sizeDelta.x < dragObject.ConfigNode.sizeMax);
    }

    private void OnBtnPlusClick()
    {
        ChangeSelectDragObjectSize(true);
    }
    
    private void OnBtnMinusClick()
    {
        ChangeSelectDragObjectSize(false);
    }

    private void ChangeSelectDragObjectSize(bool isAdd)
    {
        if (m_SelectDragObject == null) return;
        
        //改变尺寸
        float newSize;
        if (isAdd)
        {
            newSize = m_SelectDragObject.ConfigNode.size + m_SelectDragObject.ConfigNode.sizeStep;
        }
        else
        {
            newSize = m_SelectDragObject.ConfigNode.size - m_SelectDragObject.ConfigNode.sizeStep;
        }
        
        newSize = Mathf.Clamp(newSize, m_SelectDragObject.ConfigNode.sizeMin, m_SelectDragObject.ConfigNode.sizeMax);
        float oldSize = m_SelectDragObject.ConfigNode.size;
        m_SelectDragObject.ConfigNode.size = newSize;
        //刷新UI
        m_SelectDragObject.RefreshUI();
        if (!m_SelectDragObject.IsPlacementValid())
        {
            m_SelectDragObject.ConfigNode.size = oldSize;
            m_SelectDragObject.RefreshUI();
        }
        UpdateSelectCoverUI(m_SelectDragObject);
    }
    
    private void OnBtnSaveClick()
    {
        Debug.Log("保存新数据！");
        ResizeConfigData result = m_CurResizeConfigData.CopySelf();
        Close();
        m_OnSaveAction?.Invoke(result);
    }
    
    private void OnBtnCancelClick()
    {
        Debug.Log("关闭界面，不修改数据！");
        Close();
    }

    private void OnBtnRevertClick()
    {
        Debug.Log("还原数据!重置UI");
        m_CurResizeConfigData = m_SrcResizeConfigData.CopySelf();
        RefreshUI();
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
