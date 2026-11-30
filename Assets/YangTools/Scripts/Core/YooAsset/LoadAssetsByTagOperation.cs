using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YooAsset;

/// <summary>
/// 按标签批量加载资源并保留加载句柄
/// </summary>
public class LoadAssetsByTagOperation<TObject> : CustomAsyncOperation where TObject : UnityEngine.Object
{
    private enum ESteps
    {
        None,
        LoadAssets,
        CheckResult,
        Done,
    }

    private readonly string _tag;
    private ESteps _steps = ESteps.None;
    private List<AssetHandle> _handles;

    /// <summary>
    /// 资源对象集合
    /// </summary>
    public List<TObject> AssetObjects { private set; get; }


    public LoadAssetsByTagOperation(string tag)
    {
        _tag = tag;
    }
    /// <summary>
    /// 启动批量加载
    /// </summary>
    protected override void InternalStart()
    {
        _steps = ESteps.LoadAssets;
    }
    /// <summary>
    /// 加载资源并检查所有句柄的结果
    /// </summary>
    protected override void InternalUpdate()
    {
        if (_steps == ESteps.None || _steps == ESteps.Done)
            return;

        if (_steps == ESteps.LoadAssets)
        {
            ResourcePackage package = YooAssets.GetPackage("DefaultPackage");
            AssetInfo[] assetInfos = package.GetAssetInfos(_tag);
            _handles = new List<AssetHandle>(assetInfos.Length);
            foreach (var assetInfo in assetInfos)
            {
                var handle = package.LoadAssetAsync(assetInfo);
                _handles.Add(handle);
            }
            _steps = ESteps.CheckResult;
        }

        if (_steps == ESteps.CheckResult)
        {
            int index = 0;
            foreach (var handle in _handles)
            {			
                if (handle.IsDone == false)
                {
                    Progress = (float)index / _handles.Count;
                    return;
                }
                index++;
            }

            AssetObjects = new List<TObject>(_handles.Count);
            foreach (var handle in _handles)
            {
                if (handle.Status == EOperationStatus.Succeeded)
                {
                    var assetObject = handle.AssetObject as TObject;
                    if (assetObject != null)
                    {
                        AssetObjects.Add(assetObject);
                    }
                    else
                    {
                        string error = $"资源类型转换失败：{handle.AssetObject.name}";
                        Debug.LogError($"{error}");
                        AssetObjects.Clear();
                        SetFinish(false, error);
                        return;
                    }
                }
                else
                {
                    Debug.LogError($"{handle.Error}");
                    AssetObjects.Clear();
                    SetFinish(false, handle.Error);
                    return;
                }
            }

            SetFinish(true);
        }
    }
    /// <summary>
    /// 在加载失败或中止时释放已获取的句柄
    /// </summary>
    protected override void InternalDispose()
    {
        if (Status != EOperationStatus.Succeeded)
            ReleaseHandle();
    }

    /// <summary>
    /// 标记批量加载结果
    /// </summary>
    private void SetFinish(bool succeed, string error = "")
    {
        if (succeed)
            SetResult();
        else
            SetError(error);
        _steps = ESteps.Done;
    }

    /// <summary>
    /// 释放资源句柄
    /// </summary>
    public void ReleaseHandle()
    {
        if (_handles == null)
            return;

        foreach (var handle in _handles)
        {
            handle.Release();
        }
        _handles.Clear();
    }
}