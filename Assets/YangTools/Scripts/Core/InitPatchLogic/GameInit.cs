/*
 *Copyright(C) 2020 by Test 
 *All rights reserved.
 *Author:WIN-VJ19D9AB7HB 
 *UnityVersion：6000.0.23f1c1 
 *创建时间:2025-06-28 
 */  
using System;
using System.Collections;
using GameMain;
using Sirenix.OdinInspector;
using UnityEngine;  
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using YangTools;
using YangTools.Scripts.Core.YangAudio;
using YooAsset;

public class GameInit : MonoBehaviour
{
    public static GameInit Instance;
    private EPlayMode playMode;
    [LabelText("版本号(修改AS)")] [GUIColor("red")]
    public string appVersion;
    
    public void Awake()
    {
        Instance = this;
        // 每次启动明确指定模式 避免热重载保留 None
#if UNITY_EDITOR
        playMode = EPlayMode.EditorSimulateMode;
#elif UNITY_WEBGL
        playMode = EPlayMode.WebPlayMode;
#else
        playMode = EPlayMode.OfflinePlayMode;
#endif
        Application.targetFrameRate = 60;
        Application.runInBackground = true;
    }

    private void OnDestroy()
    {
        Instance = null;
    }
    
    private IEnumerator Start()
    {
        //初始化资源系统
        YooAssets.Initialize();
        //开始补丁更新流程
        var operation = new PatchOperation("DefaultPackage","",playMode);
        YooAssets.StartOperation(operation);
        yield return operation;

        yield return null;
        
        GameSceneManager.Instance.Load("GameEntry");
        //GameSceneManager.Instance.Load("PhysicsMiniGame");
    }

    public void InitializeAfterManagers()
    {
    }
} 