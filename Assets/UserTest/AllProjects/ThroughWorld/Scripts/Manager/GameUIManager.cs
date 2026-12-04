/*
 *Copyright(C) 2020 by DefaultCompany 
 *All rights reserved. 
 *Author:       DESKTOP-AJS8G4U 
 *UnityVersion：2022.1.0f1c1 
 *创建时间:         2022-08-14 
*/
using UnityEngine;
using System.Collections;
using YangTools;
using DG.Tweening;
using TMPro;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;
using YangTools.Log;
using Sirenix.OdinInspector;
using UnityEngine.SocialPlatforms.Impl;
using YangTools.Scripts.Core.YangObjectPool;
using YangTools.Scripts.Core.YangExtend;
using YangTools.Scripts.Core;
using YangTools.Scripts.Core.ResourceManager;
using YangExtend = YangTools.Scripts.Core.YangExtend.YangExtend;

/// <summary>
/// UI管理器
/// </summary>
public class GameUIManager : MonoSingleton<GameUIManager>
{
    #region UI
    public Button returnBtn;
    public Canvas uiCanvas;

    public GameObject seceneLoading;
    [SerializeField]
    private Camera uiCamera;
    public Camera UICamera => uiCamera;

    #endregion

    #region 提示
    public GameObject tipNodePrefab;
    public Transform tipsParent;

    private List<TipData> tipDatas = new List<TipData>();
    public int maxTipsShowCount = 10;

    private float interval = 0f;
    private float timer = 0;
    private int currentCount = 0;

    private const float ANI_TIME_PRE = 0.36f;
    private const float ANI_TIME_WAIT = 0.66f;
    private const float ANI_TIME_POST = 0.36f;
    private const float ANI_TIME_MOVE = 0.36f;
    #endregion

    #region 飘分
    public GameObject scorePrefab;//飘字
    public Transform scoreParent;
    private int scoreLane; // 连续飘字使用不同偏移
    private readonly List<ScoreAnimation> scoreAnimations = new List<ScoreAnimation>(); // 独立记录飘字回收期限

    /// <summary>
    /// 保存单次飘字动画及其独立回收入口
    /// </summary>
    private sealed class ScoreAnimation
    {
        public Sequence tween; // 当前动画
        public System.Action recycle; // 幂等回收入口
        public double expiresAt; // 非缩放时间回收期限
    }
    #endregion

    #region 血条
    public Transform hpBarParent;
    [HideInEditorMode]
    [ShowInInspector]
    private readonly List<HPBarObjectPoolItem> allHPBar = new List<HPBarObjectPoolItem>();
    #endregion

    #region 生命周期
    protected override void Awake()
    {
        base.Awake();
        Debuger.IsForceLog = true;
    }
    public void Update()
    {
        UpdateScoreLifetimes();
        if (Input.GetKeyDown(KeyCode.M))
        {
            AddTipsShow("测试提示！", TipsReDoType.None);
            //AddScoreShow(Vector3.zero, "-100");
            //UICommonTool.Instance.ShowTip("测试....");
            //UICommonTool.Instance.SetLoadingShow(true);
        }
        if (Input.GetKeyDown(KeyCode.N))
        {
            //UICommonTool.Instance.SetLoadingShow(false);
            UICommonTool.Instance.ShowConfirmPanel("测试", okBtnCallBack: () => { }, cancelBtnCallBack: () => { },
            isCountDownSelect: true);

        }

        timer += Time.unscaledDeltaTime;
        if (timer >= interval && tipDatas.Count > 0 && currentCount <= maxTipsShowCount)
        {
            timer = 0;
            TipShow(tipDatas[0]);
            tipDatas.RemoveAt(0);
        }

        for (int i = allHPBar.Count - 1; i >= 0; i--)
        {
            HPBarObjectPoolItem hpBar = allHPBar[i];
            if (hpBar == null || !hpBar.obj)
            {
                allHPBar.RemoveAt(i);
                continue;
            }

            if (!hpBar.HasValidTarget)
            {
                RecycleHPBar(hpBar);
                continue;
            }

            hpBar.UpdatePos();
        }
    }
    public void LateUpdate()
    {
        for (int i = allHPBar.Count - 1; i >= 0; i--)
        {
            HPBarObjectPoolItem hpBar = allHPBar[i];
            if (hpBar == null || !hpBar.obj)
            {
                allHPBar.RemoveAt(i);
                continue;
            }

            if (!hpBar.HasValidTarget)
            {
                RecycleHPBar(hpBar);
                continue;
            }

            hpBar.UpdatePos();
        }
    }

    /// <summary>
    /// 场景切换
    /// </summary>
    public void OnSceneChangeStart(string sceneName)
    {
        ClearScoreAnimations();
    }

    /// <summary>
    /// 即使动画驱动停止也保证飘字在期限内回收
    /// </summary>
    private void UpdateScoreLifetimes()
    {
        for (int i = scoreAnimations.Count - 1; i >= 0; i--)
        {
            ScoreAnimation animation = scoreAnimations[i];
            if (Time.unscaledTimeAsDouble < animation.expiresAt && animation.tween.IsActive()) continue;
            scoreAnimations.RemoveAt(i);
            animation.tween.Kill(false);
            animation.recycle();
        }
    }

    /// <summary>
    /// 清理本界面持有的飘字动画
    /// </summary>
    private void ClearScoreAnimations()
    {
        while (scoreAnimations.Count > 0)
        {
            ScoreAnimation animation = scoreAnimations[scoreAnimations.Count - 1];
            scoreAnimations.RemoveAt(scoreAnimations.Count - 1);
            animation.tween.Kill(false);
            animation.recycle();
        }
    }

    /// <summary>
    /// 界面停用时回收尚未结束的飘字
    /// </summary>
    private void OnDisable()
    {
        ClearScoreAnimations();
    }
    #endregion

    #region 提示
    /// <summary>
    ///  添加提示
    /// </summary>
    /// <param name="str">提示文字</param>
    /// <param name="tipsReDoType">重复处理(上一个提示文字相同时处理情况)</param>
    public void AddTipsShow(string str, TipsReDoType tipsReDoType = TipsReDoType.None)
    {
        //舍弃和上一个重复的提示
        if (tipsReDoType == TipsReDoType.Discard)
        {
            if (tipsNodeList.Count > 0 && tipsNodeList[0].GetComponentInChildren<TMP_Text>(true).text == str)
            {
                return;
            }
        }

        tipDatas.Add(new TipData(str));
    }

    private List<GameObject> tipsNodeList = new List<GameObject>();
    private void TipShow(TipData data)
    {
        currentCount++;

        (bool, TipObjectPoolItem) poolItem = YangObjectPool.Get<TipObjectPoolItem>().GetAwaiter().GetResult();
        GameObject obj = poolItem.Item2.obj;
        obj.transform.SetParent(tipsParent);
        obj.transform.SetAsLastSibling();
        obj.transform.localScale = Vector3.one;
        obj.transform.localPosition = Vector3.zero;
        tipsParent.gameObject.RefreshAllContentSizeFitter();

        GameObject tipObj = obj.transform.GetChild(0).gameObject;
        tipObj.GetComponentInChildren<TMP_Text>(true).text = data.tipStr;
        tipsNodeList.Add(tipObj);

        DOTween.Kill(tipObj, true);
        tipObj.SetActive(true);
        var defaultPos = tipObj.transform.localPosition;
        var startPos = defaultPos;
        startPos.x += tipObj.GetComponent<RectTransform>().rect.width;
        tipObj.transform.localPosition = startPos;
        DOTween.Sequence()
            .Append(tipObj.transform.DOLocalMoveX(defaultPos.x, ANI_TIME_PRE).SetEase(Ease.InCubic))
            .AppendInterval(ANI_TIME_WAIT * tipDatas.Count + Mathf.Max(0, currentCount - 1) * ANI_TIME_MOVE)
            .Append(tipObj.transform.DOLocalMoveX(startPos.x, ANI_TIME_POST))
            .Join(tipObj.GetComponent<CanvasGroup>().DOFade(0, ANI_TIME_POST))
            .Append(obj.GetComponent<LayoutElement>().DOPreferredSize(new Vector2(0, 0), ANI_TIME_MOVE))
            .OnComplete(() =>
            {
                currentCount--;
                tipsNodeList.Remove(tipObj);
                tipObj.SetActive(false);
                tipObj.transform.localPosition = defaultPos;
                tipObj.GetComponent<CanvasGroup>().alpha = 1;
                YangObjectPool.Recycle(poolItem.Item2);
                obj.GetComponent<LayoutElement>().preferredHeight = 100;
            })
            .SetTarget(tipObj)
            .SetUpdate(true);
    }
    #endregion

    #region 飘分
    /// <summary>
    /// 添加飘分
    /// </summary>
    /// <param name="worldPos">世界坐标</param>
    /// <param name="text">文字</param>
    /// <param name="color">颜色</param>
    public void AddScoreShow(Vector3 worldPos, string text, Color color = default, ScoreAniType scoreAniType = ScoreAniType.Ani2)
    {
        ScoreData scoreData = new ScoreData();
        scoreData.worldPos = worldPos;
        scoreData.worldText = text;
        scoreData.textColor = color == default ? Color.white : color;
        scoreData.scoreAniType = scoreAniType;
        StartScoreUIShow(scoreData);
    }
    /// <summary>
    /// 播放飘字并登记独立于动画驱动的回收期限
    /// </summary>
    private void StartScoreUIShow(ScoreData scoreData)
    {
        if (!TryGetScoreLocalPosition(scoreData.worldPos, out Vector3 pos))
        {
            return;
        }

        (bool, ScoreObjectPoolItem) poolItem = YangObjectPool.Get<ScoreObjectPoolItem>().GetAwaiter().GetResult();
        if (poolItem.Item2 == null || poolItem.Item2.obj == null)
        {
            return;
        }

        GameObject score = poolItem.Item2.obj;
        score.transform.SetAsLastSibling();
        score.transform.localPosition = pos;
        TMP_Text scoreText = score.GetComponentInChildren<TMP_Text>(true);
        CanvasGroup canvasGroup = scoreText != null ? scoreText.GetComponent<CanvasGroup>() : null;
        if (scoreText == null || canvasGroup == null)
        {
            YangObjectPool.Recycle(poolItem.Item2);
            return;
        }

        scoreText.text = scoreData.worldText;
        scoreText.color = scoreData.textColor;

        var defaultPos = scoreText.transform.localPosition;
        int lane = scoreLane++ % 3;
        if (scoreLane >= 3000) scoreLane = 0;
        Vector3 startPos = defaultPos + new Vector3((lane - 1) * 35f, lane * 22f, 0);
        scoreText.transform.localPosition = startPos;
        canvasGroup.alpha = 1f;
        scoreText.transform.localScale = Vector3.one;

        bool isRecycled = false;
        ScoreAnimation animation = null;
        void RecycleScore()
        {
            if (isRecycled)
            {
                return;
            }

            isRecycled = true;
            if (animation != null) scoreAnimations.Remove(animation);
            if (scoreText != null)
            {
                scoreText.transform.localPosition = defaultPos;
                scoreText.transform.localScale = Vector3.one;
            }
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
            YangObjectPool.Recycle(poolItem.Item2);
        }

        void UpdateScorePosition()
        {
            if (TryGetScoreLocalPosition(scoreData.worldPos, out Vector3 updatedPos))
            {
                score.transform.localPosition = updatedPos;
            }
        }

        Sequence sequence = DOTween.Sequence();
        switch (scoreData.scoreAniType)
        {
            case ScoreAniType.Ani2:
                {
                    sequence
                        .Append(scoreText.transform.DOLocalMoveY(startPos.y + 120, 1f))
                        .AppendInterval(0.2f)
                        .Join(canvasGroup.DOFade(0f, 0.2f));
                    sequence.SetEase(Ease.Linear);
                }
                break;
            case ScoreAniType.Ani3:
                {
                    canvasGroup.alpha = 0;
                    sequence
                        .Append(scoreText.transform.DOLocalMoveY(startPos.y + 120, 0.25f))
                        .Join(canvasGroup.DOFade(1, 0.2f))
                        .AppendInterval(0.5f)
                        .Append(scoreText.transform.DOLocalMoveY(startPos.y + 160, 0.15f))
                        .Append(canvasGroup.DOFade(0, 0.15f));
                    sequence.SetEase(Ease.Linear);
                }
                break;
            case ScoreAniType.Ani1:
            default:
                {
                    sequence
                        .Append(scoreText.transform.DOScale(0.8f, 0.2f))
                        .Append(scoreText.transform.DOLocalMoveY(startPos.y + 6, 0.2f))
                        .Join(scoreText.transform.DOScale(1f, 0.2f))
                        .Append(scoreText.transform.DOScale(0.6f, 0.2f).SetEase(Ease.InCubic))
                        .Append(canvasGroup.DOFade(0, 0.2f));
                }
                break;
        }

        sequence
            .OnUpdate(UpdateScorePosition)
            .OnComplete(RecycleScore)
            .OnKill(RecycleScore)
            .SetTarget(score)
            .SetUpdate(UpdateType.Normal, true)
            .SetAutoKill(true);
        animation = new ScoreAnimation
        {
            tween = sequence,
            recycle = RecycleScore,
            expiresAt = Time.unscaledTimeAsDouble + sequence.Duration(false) + 0.25d
        };
        scoreAnimations.Add(animation);
        sequence.Play();
    }

    /// <summary>
    /// 将飘字世界坐标转换为 UI 局部坐标
    /// </summary>
    private bool TryGetScoreLocalPosition(Vector3 worldPosition, out Vector3 localPosition)
    {
        localPosition = default;
        CameraManager cameraManager = CameraManager.Instance;
        if (cameraManager == null || cameraManager.PlayerCamera == null || uiCanvas == null || scoreParent == null)
        {
            return false;
        }

        localPosition = YangExtend.WorldPosToUILocalPos(
            cameraManager.PlayerCamera,
            uiCanvas.worldCamera,
            worldPosition,
            scoreParent);
        return true;
    }
    #endregion

    #region 血条
    /// <summary>
    /// 添加血条
    /// </summary>
    /// <param name="_target">跟随目标</param>
    /// <param name="text">文字</param>
    /// <param name="color">颜色</param>
    public async Task<HPBarObjectPoolItem> GetHPBar(Transform _target, string text, Color color = default)
    {
        if (!_target)
        {
            return null;
        }

        HPBarData data = new HPBarData();
        data.target = _target;
        data.text = text;
        data.textColor = color == default ? Color.white : color;
        data.hpValue = 1f;
        data.mpValue = 1f;

        HPBarObjectPoolItem temp = await CreateHPBar(data);
        return temp;
    }
    /// <summary>
    /// 创建血条
    /// </summary>
    private async Task<HPBarObjectPoolItem> CreateHPBar(HPBarData hpBarData)
    {
        if (hpBarData == null || !hpBarData.target)
        {
            return null;
        }

        (bool, HPBarObjectPoolItem) poolItem = await YangObjectPool.Get<HPBarObjectPoolItem>();
        if (poolItem.Item2 == null)
        {
            return null;
        }

        if (!hpBarData.target)
        {
            YangObjectPool.Recycle(poolItem.Item2);
            return null;
        }

        Vector3 pos = YangExtend.WorldPosToUILocalPos(CameraManager.Instance.PlayerCamera, GameUIManager.Instance.uiCanvas.worldCamera, hpBarData.target.position, hpBarParent);
        poolItem.Item2.InitData(hpBarData);
        GameObject hpBar = poolItem.Item2.obj;
        hpBar.transform.SetAsLastSibling();
        hpBar.transform.localPosition = pos;
        allHPBar.Add(poolItem.Item2);

        return poolItem.Item2;
    }
    /// <summary>
    /// 回收血条
    /// </summary>
    public void RecycleHPBar(HPBarObjectPoolItem poolItem)
    {
        if (poolItem == null)
        {
            return;
        }

        allHPBar.Remove(poolItem);
        if (poolItem.IsInPool)
        {
            return;
        }

        YangObjectPool.Recycle(poolItem);
    }
    #endregion

    #region 场景加载
    /// <summary>
    /// 开始场景加载
    /// </summary>
    public void StartSeceneLoading()
    {
        seceneLoading.gameObject.SetActive(true);
    }
    /// <summary>
    /// 结束场景加载
    /// </summary>
    public void EndSeceneLoading()
    {
        seceneLoading.gameObject.SetActive(false);
    }
    #endregion
}

#region 提示
/// <summary>
/// 对象池提示对象
/// </summary>
public class TipObjectPoolItem : IPoolItem<TipObjectPoolItem>
{
    public string Name { get; set; }
    public string PoolKey { get; set; }
    public bool IsInPool { get; set; }
    public GameObject obj;
    public TipObjectPoolItem()
    {
 
    }
    public TipObjectPoolItem(string arg)
    {
    
    }

    public Task OnCreate()
    {
        GameObject tempObj = GameObject.Instantiate(GameResourceManager.Instance.ResourceLoad("UI/UICommon/TipsNode"), Vector3.zero, Quaternion.identity);
        obj = tempObj;
        return Task.CompletedTask;
    }

    public void OnGet()
    {
        obj.DefaultGameObjectOnGet(GameUIManager.Instance.tipsParent.transform);
    }
    public void OnRecycle()
    {
        obj.DefaultGameObjectRecycle();
    }
    public void OnDestroy()
    {
        obj.DefaultGameObjectDestroy();
    }
}
/// <summary>
/// 提示信息
/// </summary>
public class TipData
{
    /// <summary>
    /// 提示文字
    /// </summary>
    public string tipStr;
    public TipData(string _str)
    {
        tipStr = _str;
    }
}

/// <summary>
/// 重复处理
/// </summary>
public enum TipsReDoType
{
    /// <summary>
    /// 默认(允许重复)
    /// </summary>
    None,
    /// <summary>
    /// 舍弃
    /// </summary>
    Discard,
}
#endregion

#region 飘分 
/// <summary>
/// 对象池飘分对象
/// </summary>
public class ScoreObjectPoolItem : IPoolItem<ScoreObjectPoolItem>
{
    public string Name { get; set; }
    public string PoolKey { get; set; }
    public bool IsInPool { get; set; }

    public GameObject obj;
    public ScoreObjectPoolItem()
    {
       
    }

    public Task OnCreate()
    {
        GameObject tempObj = GameObject.Instantiate(GameResourceManager.Instance.ResourceLoad("UI/UICommon/WordUI"), GameUIManager.Instance.scoreParent);
        obj = tempObj;
        return Task.CompletedTask;
    }

    public void OnGet()
    {
        obj.DefaultGameObjectOnGet(GameUIManager.Instance.scoreParent);

    }
    public void OnRecycle()
    {
        obj.DefaultGameObjectRecycle();
    }
    public void OnDestroy()
    {
        obj.DefaultGameObjectDestroy();
    }
}
/// <summary>
/// 飘分数据
/// </summary>
public class ScoreData
{
    public Vector3 worldPos;
    public string worldText;
    public Color textColor;
    public ScoreAniType scoreAniType;
}
/// <summary>
/// 飘分动画
/// </summary>
public enum ScoreAniType
{
    None,
    /// <summary>
    /// 缩放向上--抄蛋壳特工队
    /// </summary>
    Ani1,
    /// <summary>
    /// 向上飘
    /// </summary>
    Ani2,
    /// <summary>
    /// 向上飘--中间停顿
    /// </summary>
    Ani3,
}
#endregion

#region 血条
/// <summary>
/// 对象池血条对象
/// </summary>
public class HPBarObjectPoolItem : IPoolItem<HPBarObjectPoolItem>
{
    public string Name { get; set; }
    public string PoolKey { get; set; }
    public bool IsInPool { get; set; }
    public GameObject obj;
    public TMP_Text text;
    public Slider hpSlider;
    public Slider mpSlider;

    public Vector3 targetPos;

    private HPBarData hpBarData;
    internal bool HasValidTarget => hpBarData != null && hpBarData.target;
    public HPBarObjectPoolItem()
    {

    }
    public void InitData(HPBarData _hpBarData)
    {
        hpBarData = _hpBarData;
        text.text = hpBarData.text;
        hpSlider.value = hpBarData.hpValue;
        mpSlider.value = hpBarData.mpValue;
    }
    public void UpdatePos()
    {
        targetPos = YangExtend.WorldPosToUILocalPos(CameraManager.Instance.PlayerCamera, GameUIManager.Instance.uiCanvas.worldCamera, hpBarData.target.position, GameUIManager.Instance.hpBarParent);
        obj.transform.localPosition = Vector3.Lerp(obj.transform.localPosition, targetPos, Time.deltaTime * 10);
    }
    /// <summary>
    /// 控制显隐
    /// </summary>
    public void ToogleHPBar(bool isShow)
    {
        obj.SetActive(isShow);
    }
    /// <summary>
    /// 更新数据显示 
    /// </summary>
    public void UpdateData(GameActor gameActor)
    {
        if (gameActor is RoleBase role)
        {
            hpBarData.hpValue = role.HealthControl.GetPercentHp();
            text.text = hpBarData.text + $"  血量:{role.HealthControl.GetCurrentHp()}";
            hpSlider.value = hpBarData.hpValue;
            mpSlider.value = hpBarData.mpValue;
        }
    }

    public async Task OnCreate()
    {
        GameObject tempObj = await ResourceManager.InstantiateGameObject("HPBarUI", GameUIManager.Instance.hpBarParent,false);
        //GameObject tempObj = GameObject.Instantiate(GameResourceManager.Instance.ResourceLoad("UI/UICommon/HPBarUI"), GameUIManager.Instance.hpBarParent);
        obj = tempObj;
        //设置显示
        text = obj.transform.GetChild(0).gameObject.GetComponentInChildren<TMP_Text>(true);
        hpSlider = obj.transform.GetChild(1).gameObject.GetComponentInChildren<Slider>(true);
        mpSlider = obj.transform.GetChild(2).gameObject.GetComponentInChildren<Slider>(true);
    }

    public void OnGet()
    {
        obj.DefaultGameObjectOnGet(GameUIManager.Instance.hpBarParent);
    }
    public void OnRecycle()
    {
        obj.DefaultGameObjectRecycle();
    }
    public void OnDestroy()
    {
        obj.DefaultGameObjectDestroy();
    }
}
/// <summary>
/// 血条数据
/// </summary>
public class HPBarData
{
    public Transform target;
    public string text;
    public Color textColor;
    public float hpValue;
    public float mpValue;
}
#endregion
