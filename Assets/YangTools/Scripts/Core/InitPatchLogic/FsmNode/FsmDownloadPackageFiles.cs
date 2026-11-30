using System.Collections;
using UniFramework.Machine;
using UnityEngine;
using YooAsset;

namespace GameMain
{
    public class FsmDownloadPackageFiles : IStateNode
    {
        private StateMachine machine;

        public FsmDownloadPackageFiles() { }

        void IStateNode.OnCreate(StateMachine machine)
        {
            this.machine = machine;
        }
        void IStateNode.OnEnter()
        {
            PatchStepsChange temp = new PatchStepsChange
            {
                Tips = "开始下载补丁文件"
            };
            temp.SendEvent();
            GameInit.Instance.StartCoroutine(BeginDownload());
        }
        void IStateNode.OnUpdate()
        {
        }
        void IStateNode.OnExit()
        {
        }

        private IEnumerator BeginDownload()
        {
            var downloader = (ResourceDownloaderOperation)machine.GetBlackboardValue("Downloader");
            downloader.DownloadError += WebFileDownloadFailed.SendEventMessage;
            downloader.DownloadProgressChanged += DownloadUpdate.SendEventMessage;
            try
            {
                downloader.StartDownload();
                yield return downloader;
            }
            finally
            {
                downloader.DownloadError -= WebFileDownloadFailed.SendEventMessage;
                downloader.DownloadProgressChanged -= DownloadUpdate.SendEventMessage;
            }

            // 检测下载结果
            if (downloader.Status != EOperationStatus.Succeeded)
            {
                yield break;
            }

            machine.ChangeState<FsmDownloadPackageOver>();
        }
    }
}