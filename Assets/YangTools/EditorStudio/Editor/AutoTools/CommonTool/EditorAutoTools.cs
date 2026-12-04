#if UNITY_EDITOR
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEditor.U2D.SpritePacking;
using UnityEngine.Networking;
using UnityEngine.UI;
using YangTools.Scripts.Core;
using YangTools.Scripts.Core.YangExtend;
using YangTools.Translate;
using Debug = UnityEngine.Debug;
using Text = UnityEngine.UI.Text;

namespace YangTools
{
    #region 工具类--显示在unity面板上

    /// <summary>
    /// 工具类
    /// </summary>
    public static partial class EditorAutoTools
    {
        static string currentFloder = "Assets/Resources/Prefabs/Monster";
        static string targetFloder = "Assets/Resources/UI/Monster/New";

        /// <summary>
        /// 输出字符串
        /// </summary>
        public static ConsleString consleString = new ConsleString();

        #region 测试

        [MenuItem(SettingInfo.MenuPath + "TestScript", priority = 100000)]
        public static async void TestScript()
        {
            Debug.LogError("测试输出");
            //TestTask();
            //TestUniTask();
            //SendEmail();
            // TestFun22();

            // int count = 0;
            //
            // for(int i=0;i<100;i++)
            // {
            //     Interlocked.Increment(ref count);//c#提供的原子操作
            // }
            // Parallel.For(0,1000, i =>
            // {
            //     
            // });
            // //await TestTask().ConfigureAwait(false);//同步上下文,是否返回上一个线程来执行下面的操作
            //
            // var semaphore = new Semaphore(3, 3);//3个窗口,初始3个空闲
            // int[] array = Enumerable.Range(1, 20).ToArray();
            // int[] result = array.AsParallel().AsOrdered().Select(TestAsyncFun).ToArray();
            // int TestAsyncFun(int input)
            // {
            //     semaphore.WaitOne();
            //     Thread.Sleep(300);
            //     semaphore.Release();
            //     return input * 2;
            // }
            //
            // semaphore.Dispose();
        }

        public static void TestFun22()
        {
            DataTable temp = new DataTable();
            int tempValue1 = 10;
            //string temstr = string.Format("1+1/2+1*2+{0}", tempValue1);
            string temstr = "1+1/2+1*2+tempValue1".Replace(nameof(tempValue1), tempValue1.ToString());
            Debug.LogError($"测试1:{temstr}");
            object valueObj = temp.Compute(temstr, string.Empty);
            float.TryParse(valueObj.ToString(), out var result);
            Debug.LogError($"测试2:{result}");
        }

        static async Task TestTask()
        {
            Debug.LogError($"{Time.frameCount}");
            await Task.CompletedTask;
            //await Task.Yield();
            Debug.LogError($"{Time.frameCount}");
        }

        /// <summary> 
        /// 发送邮件 
        /// </summary> 
        static void SendEmail()
        {
            string mailSender = "enunang@foxmail.com";
            var mailMessage = new MailMessage();
            // 发送人 
            mailMessage.From = new MailAddress(mailSender);
            // 收件人 可以多个 
            mailMessage.To.Add(mailSender);
            // 标题 
            mailMessage.Subject = "邮件标题";
            // 正文 
            mailMessage.Body += "邮件正文";
            //添加附件-日志文件 
            //if (System.IO.File.Exists(outputLog)) mailMessage.Attachments.Add(new Attachment(outputLog)); 

            SmtpClient smtpServer = new SmtpClient("smtp.qq.com");
            // 所使用邮箱的SMTP服务器 
            // 账号授权码 邮箱开通SMTP服务，可生成授权码 
            smtpServer.Credentials = new System.Net.NetworkCredential(mailSender, "密码") as ICredentialsByHost;
            smtpServer.EnableSsl = true;
            ServicePointManager.ServerCertificateValidationCallback = delegate(object s, X509Certificate certificate,
                X509Chain chain, SslPolicyErrors sslPolicyErrors)
            {
                return true;
            };
            //发送邮件回调方法 
            smtpServer.SendCompleted += new SendCompletedEventHandler((a, b) => { Debug.LogError("发送邮件完成"); });

            //同步发送 
            //smtpServer.Send(mailMessage);
            //异步发送 
            smtpServer.SendAsync(mailMessage, new object());
        }

        public static async void TestUniTask()
        {
            //Debug.LogError($"测试:{DateTime.Now}");
            //ResourceRequest loadOperation = Resources.LoadAsync<TextAsset>("test");
            //UnityEngine.Object text = await loadOperation;
            //Debug.LogError($"测试:{((TextAsset)text).text}");
            //Debug.LogError($"测试:{DateTime.Now}");

            //Debug.LogError($"测试:{DateTime.Now}");
            //await Resources.LoadAsync<TextAsset>("test").ToUniTask(
            //    Progress.CreateOnlyValueChanged<float>((p) =>
            //    {
            //        Debug.LogError($"测试:{p}");
            //    }));
            //Debug.LogError($"测试:{DateTime.Now}");

            //Debug.LogError($"测试:{DateTime.Now}");
            //await UniTask.Delay(100);
            //Debug.LogError($"测试:{DateTime.Now}");

            //Debug.LogError($"测试:{DateTime.Now}");
            //await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
            //Debug.LogError($"测试:{DateTime.Now}");

            //Debug.LogError($"测试:{DateTime.Now}");
            //var one = UniTask.WaitUntil(() => { return true; });
            //var two = UniTask.WaitUntil(() => { return true; });
            //await UniTask.WhenAny(one, two);
            //await UniTask.WhenAll(one, two);
            //Debug.LogError($"测试:{DateTime.Now}");

            //Debug.LogError($"测试:{DateTime.Now}");
            //TestUni1();
            //token.Cancel();//只能使用一次
            //token.Dispose();
            //token = CancellationTokenSource.CreateLinkedTokenSource();
            //Debug.LogError($"测试:{DateTime.Now}");

            ////超时
            //Debug.LogError($"测试:{DateTime.Now}");
            //TestUni3("url", 2).Forget();//异步调用
            //Debug.LogError($"测试:{DateTime.Now}");

            //手动调用结束
            //Debug.LogError($"测试:{DateTime.Now}");
            //UniTaskCompletionSource source = new UniTaskCompletionSource();
            //TestUni4(() =>
            //{
            //    Debug.LogError("回调测试");
            //}, source).Forget();
            //await source.Task;
            //Debug.LogError($"测试:{DateTime.Now}");

            //Debug.LogError($"测试:{DateTime.Now}");
            //TestUni5().Forget();
            //Debug.LogError($"测试:{DateTime.Now}");
        }

        static CancellationTokenSource token = null /*CancellationTokenSource.CreateLinkedTokenSource()*/;

        public static async void TestUni1()
        {
            try
            {
                await TestUni2(token.Token);
            }
            catch (OperationCanceledException e)
            {
                Debug.LogError("取消task");
            }

            bool cancelled = await UniTask.Delay(1000).SuppressCancellationThrow(); //忽略取消task的异常抛出
            if (cancelled)
            {
                Debug.LogError("取消task");
            }
        }

        public static async UniTask TestUni2(CancellationToken token)
        {
            await UniTask.Delay(1000, cancellationToken: token);
            Debug.LogError($"测试:TestUni2");
        }

        public static async UniTask<string> TestUni3(string url, float timeOut)
        {
            var cts = new CancellationTokenSource();
            cts.CancelAfterSlim(TimeSpan.FromSeconds(timeOut)); //超时设置

            var (cancelOrFailed, result) = await UnityWebRequest.Get(url).SendWebRequest().WithCancellation(cts.Token)
                .SuppressCancellationThrow();
            if (!cancelOrFailed)
            {
                return result.downloadHandler.text.Substring(0, 10);
            }

            return "取消或超时";
        }

        public static async UniTask TestUni4(Action callBack, UniTaskCompletionSource source)
        {
            if (true)
            {
                callBack?.Invoke();
                source.TrySetResult();
                //失败
                source.TrySetException(new SystemException());
                //取消
                source.TrySetCanceled();
            }
        }

        public static async UniTask TestUni5()
        {
            //线程切换
            int result = 0;
            await UniTask.RunOnThreadPool(() => { result = 1; });
            await UniTask.SwitchToMainThread();
            Debug.LogError($"测试:{result}");

            string fileNeme = "url";
            await UniTask.SwitchToThreadPool();
            string fileContent = await File.ReadAllTextAsync(fileNeme);
            await UniTask.Yield(PlayerLoopTiming.Update); //只要调用yield就会回到主线程
            Debug.LogError($"测试:{fileContent}");
        }

        #endregion

        #region 复制文件

        [MenuItem(SettingInfo.YongToolsFunctionPath + "CopyToFolder")]
        public static void CopyToTargetFolder()
        {
            //读id文件
            TextAsset idList = AssetDatabase.LoadAssetAtPath<TextAsset>($"{targetFloder}/ID.txt");
            string idListStr = idList.text;
            string[] tempList = idListStr.Split('\n', '\r');

            List<string> newList = new List<string>();
            for (int i = 0; i < tempList.Length; i++)
            {
                if (!string.IsNullOrEmpty(tempList[i]))
                {
                    newList.Add(tempList[i]);
                }
            }

            for (int i = 0; i < newList.Count; i++)
            {
                try
                {
                    string name = newList[i];
                    var ss = $"{currentFloder}/Monster_{name}";
                    // 加载资源
                    GameObject obj =
                        AssetDatabase.LoadAssetAtPath($"{currentFloder}/Monster_{name}.prefab", typeof(GameObject)) as
                            GameObject;
                    // 以模板创建
                    UnityEngine.Object obj2 = PrefabUtility.InstantiatePrefab(obj);
                    // 创建资源
                    PrefabUtility.SaveAsPrefabAsset((GameObject)obj2, $"{targetFloder}/{name}.prefab",
                        out bool success);

                    if (success)
                    {
                        Debug.LogError($"{newList[i]}:复制成功");
                    }
                    else
                    {
                        Debug.LogError($"{newList[i]}:复制失败");
                    }

                    Resources.UnloadAsset(obj);
                    Resources.UnloadAsset(obj2);
                }
                catch (System.Exception)
                {
                    Debug.LogError($"{newList[i]}:复制失败");
                }
            }

            Resources.UnloadAsset(idList);
            // 刷新编辑器，使刚创建的资源立刻被导入，才能接下来立刻使用上该资源
            AssetDatabase.Refresh();
            Debug.LogError("Copy完成");
        }

        /// <summary>
        /// 占位用--工具脚本需要MonoBehaviour站位
        /// </summary>
        public class MySample : MonoBehaviour
        {
        }

        #endregion

        #region 快捷工具

        [MenuItem(SettingInfo.YongToolsFunctionPath + "移除选中预制体的丢失脚本")]
        public static void RemoveMissScript()
        {
            GameObject[] objs = Selection.gameObjects;
            int count = 0;
            for (int i = 0; i < objs.Length; i++)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(objs[i]);
                count += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(objs[i]);
                EditorUtility.SetDirty(objs[i]);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("移除丢失脚本结束", $"移除丢失脚本数量:{count}", "OK");
        }

        /// <summary>
        /// 删除所有动画事件
        /// </summary>
        [MenuItem(SettingInfo.YongToolsFunctionPath + "移除选中动画文件所有动画事件")]
        public static void RemoveAllAnimationEvent()
        {
            GameObject[] objs = Selection.gameObjects;
            for (int i = 0; i < objs.Length; i++)
            {
                GameObject item = objs[i];
                string modelPath = AssetDatabase.GetAssetPath(item);
                ModelImporter modelImporter = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if (modelImporter == null)
                {
                    continue;
                }

                ModelImporterClipAnimation[] tempModelClips =
                    new ModelImporterClipAnimation[modelImporter.clipAnimations.Length];
                for (int k = 0; k < modelImporter.clipAnimations.Length; k++)
                {
                    tempModelClips[k] = modelImporter.clipAnimations[k];
                    tempModelClips[k].events = new AnimationEvent[0];
                }

                modelImporter.clipAnimations = tempModelClips;
                modelImporter.SaveAndReimport();
                EditorUtility.SetDirty(modelImporter);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.LogError("移除动画事件结束!");
        }

        #endregion

        #region 文件夹下图片重命名

        [MenuItem(SettingInfo.YongToolsFunctionPath + "文件夹下图片重命名")]
        public static void ResetName()
        {
            string path = SelectFolder();

            BaiduTranslate baiduTranslate = new BaiduTranslate("", "");
            try
            {
                string[] imageExtensions = new string[] { ".jpg", ".png" }; // 这里列举了常见的图像格式作为示例

                string[] filesInFolder = Directory.GetFiles(path);
                foreach (string file in filesInFolder)
                {
                    if (imageExtensions.Contains(Path.GetExtension(file).ToLower()))
                    {
                        //Debug.LogError("发现图像文件: " + Path.GetFileName(file));

                        string oldFileName = Path.GetFileNameWithoutExtension(file); // 原始文件名
                        string newFileName =
                            baiduTranslate.Translate(oldFileName, LanguageType.Zh, LanguageType.En); // 新文件名
                        newFileName = newFileName.Replace(" ", "");

                        var newFile = file.Replace(oldFileName, newFileName);
                        //Debug.LogError("图片" + file + "|" + newFile);
                        Thread.Sleep(1002);
                        try
                        {
                            File.Move(file, newFile); // 调用File.Move()函数进行重命名操作
                            //Debug.LogError("图片已经被重命名为" + newFileName);
                        }
                        catch (Exception e)
                        {
                            Debug.LogError("发生错误：" + e.Message);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError("错误信息: " + e.Message);
            }
        }

        //选择文件夹
        private static string SelectFolder()
        {
            string pathKey = $"SelectFolder";
            var path = EditorPrefs.GetString(pathKey);
            path = EditorUtility.SaveFolderPanel("选择文件夹", path, "");
            EditorPrefs.SetString(pathKey, path);
            return path;
        }

        #endregion

        #region Luban快捷

        [MenuItem(SettingInfo.MenuPath + "更新表格")]
        public static void UpdateLubanData()
        {
            // 设置BAT文件的路径
            string batFilePath = @"LubanTool/gen_code_json.bat";
            string path = Path.Combine(Environment.CurrentDirectory,batFilePath);
            path = path.Replace('\\','/');
            Debug.LogError($"{path}");
            // 创建ProcessStartInfo对象
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = path,
                WorkingDirectory = Path.Combine(Environment.CurrentDirectory,"LubanTool"),
                UseShellExecute = true, // 使用Shell执行，这对于运行BAT文件是必需的
                CreateNoWindow = false, // 显示窗口（如果你的BAT文件中有窗口的话）
                RedirectStandardOutput = false, // 不重定向输出（如果你的应用需要读取输出的话，可以设置为true）
                RedirectStandardError = false, // 不重定向错误输出（如果你的应用需要读取错误输出的话，可以设置为true）
            };
            // 创建Process对象并启动它
            using (Process process = Process.Start(startInfo))
            {
                //等待进程退出（等待BAT文件执行完成）
                process?.WaitForExit();
            }
            Debug.Log("BAT文件执行完成。");
        }
   
        /// <summary>
        /// 处理Cmd命令
        /// </summary>
        /// <param name="cmd">cmd排头</param>
        /// <param name="argument">执行命令</param>
        /// <param name="wait"></param>
        public static bool ProcessCmdCommand(string cmd, string argument = null, bool wait = true)
        {
            Debug.Log($"cmd:{cmd.Colored("green")} argument:{argument.Colored("green")} wait:{wait.ToString().Colored("green")}");
            if (SystemInfo.operatingSystemFamily == OperatingSystemFamily.MacOSX)
            {
                string command = argument == null ? cmd : $"{cmd} {argument}";
                string tempFileName = "ProcessCmdCommand.sh";
                File.WriteAllText(tempFileName, command);
                Process process = new Process
                {
                    StartInfo =
                    {
                        FileName = "/bin/bash",
                        Arguments = tempFileName,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };
                process.Start();

                string outputInfo = process.StandardOutput.ReadToEnd();
                string outputError = process.StandardError.ReadToEnd();
                process.WaitForExit();
                int exitCode = process.ExitCode;

                if (!string.IsNullOrEmpty(outputInfo)) Debug.Log(outputInfo);
                if (!string.IsNullOrEmpty(outputError)) Debug.LogWarning(outputError);
                //File.Delete(tempFileName);
                return exitCode == 0;
            }
            else if (SystemInfo.operatingSystemFamily == OperatingSystemFamily.Windows)
            {
                ProcessStartInfo start = new ProcessStartInfo(cmd)
                {
                    Arguments = argument ?? cmd,
                    CreateNoWindow = false,
                    ErrorDialog = true,
                    UseShellExecute = true,
                    RedirectStandardOutput = false,
                    RedirectStandardError = false,
                    RedirectStandardInput = false,
                };

                Process p = Process.Start(start);
                if (p == null) return false;
                if (wait)
                {
                    p.WaitForExit();
                    var exitCode = p.ExitCode;
                    p.Close();
                    return exitCode == 0;
                }
                else
                {
                    return true;
                }
            }
            else
            {
                throw new Exception("UnKnow 操作系统");
            }
        }

        private static string Colored(this string content, string color = "cyan")
        {
            return $"<color={color}>{content}</color>";
        }
        #endregion

        #region 图片切割

        [MenuItem(SettingInfo.MenuPath + "一键切图")]   
        public static void ClipTexture()
        {
            Texture2D[] texture2Ds = GetSelectObject();
            foreach(Texture2D texture2D in texture2Ds)
            {
                string path = AssetDatabase.GetAssetPath(texture2D);
                TextureImporter textureImporter = AssetImporter.GetAtPath(path) as TextureImporter;
                if (textureImporter != null)
                {
                    textureImporter.textureType = TextureImporterType.Sprite;
                    textureImporter.spriteImportMode = SpriteImportMode.Multiple;
                    //记得精灵的尺寸是从左下角开始计算的（左下角为原点，向右上增大）
                    SpriteMetaData[] spriteMetaDatas = new SpriteMetaData[2]
                    {
                        GetSpriteMetaData("01",
                            new Rect(0, texture2D.height / 2f, texture2D.width, texture2D.height / 2f),
                            new Vector2(0.5f, 0.5f), new Vector4(0, 0, 0, 0), 9),
                        GetSpriteMetaData("02",
                            new Rect(0, 0, texture2D.width, texture2D.height / 2f),
                            new Vector2(0.5f, 0.5f), new Vector4(0, 0, 0, 0), 9),
                    };
                    textureImporter.spritesheet = spriteMetaDatas;
                    textureImporter.SaveAndReimport();
                }
            }
        }
        
        static SpriteMetaData GetSpriteMetaData(string Name,Rect Rect, Vector2 Pivot, Vector4 Border, int AlignmentType)
        {
            return new SpriteMetaData()
            {
                name = Name,//名字
                rect = Rect, //精灵大小
                pivot = Pivot, //锚点
                border = Border, //包围盒
                alignment = AlignmentType, //这个就是记录了你的锚点类型，居中，中左，中右。。。 0~9正好对应编辑器里10个状态
            };
        }

        public static Texture2D[] GetSelectObject()
        {
            return Selection.GetFiltered<Texture2D>(SelectionMode.DeepAssets);
        }
        #endregion
    }

    #endregion

    #region 资源管理器监听

    /// <summary>
    /// 资源流程管理
    /// </summary>
    public class AssetChangeListener : AssetPostprocessor
    {
        #region 预制体更改

        /// <summary>
        /// 预制体修改监听
        /// </summary>
        [InitializeOnLoadMethod]
        private static void PrefabStageListen()
        {
            // 打开Prefab编辑界面回调
            UnityEditor.SceneManagement.PrefabStage.prefabStageOpened += OnPrefabOpened;
            // Prefab被保存之前回调
            UnityEditor.SceneManagement.PrefabStage.prefabSaving += OnPrefabSaving;
            // Prefab被保存之后回调
            UnityEditor.SceneManagement.PrefabStage.prefabSaved += OnPrefabSaved;
            // 关闭Prefab编辑界面回调
            UnityEditor.SceneManagement.PrefabStage.prefabStageClosing += OnPrefabClosing;
        }

        private static void OnPrefabOpened(UnityEditor.SceneManagement.PrefabStage prefabStage)
        {
        }

        private static void OnPrefabSaving(GameObject prefab)
        {
        }

        private static void OnPrefabSaved(GameObject prefab)
        {
        }

        private static void OnPrefabClosing(UnityEditor.SceneManagement.PrefabStage prefabStage)
        {
        }

        #endregion

        #region 资源导入+更改
        //所有的资源的导入，删除，移动，都会调用此方法
        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            foreach (string str in importedAssets)
            {
                //导入
            }

            foreach (string str in deletedAssets)
            {
                //删除
            }

            foreach (string str in movedAssets)
            {
                //移动结束位置
            }

            foreach (string str in movedFromAssetPaths)
            {
                //移动起始位置
            }
        }

        //模型导入之前调用
        public void OnPreprocessModel()
        {
            //该方法有问题,每次更改模型都会调用
            return;
            ModelImporter modelImporter = this.assetImporter as ModelImporter;
            modelImporter.isReadable = false;
            modelImporter.meshCompression = ModelImporterMeshCompression.Off;

            //带动画的FBX资源
            if ( /*assetPath.Contains("Arts") &&*/ assetPath.EndsWith("_anim.fbx"))
            {
                modelImporter.importAnimation = true;
                modelImporter.importBlendShapes = true;
                modelImporter.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            }
            //蒙皮模型
            else if ( /*assetPath.Contains("Arts") &&*/ assetPath.EndsWith("_skin.fbx"))
            {
                modelImporter.importAnimation = false;
                modelImporter.importBlendShapes = false;
                modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                modelImporter.meshCompression = ModelImporterMeshCompression.Medium;
                modelImporter.importCameras = false;
                modelImporter.importLights = false;
            }
        }

        //模型导入之后调用
        public void OnPostprocessModel(GameObject go)
        {
        }

        //纹理导入之前调用
        public void OnPreprocessTexture()
        {
            // 判断导入资源路径中是否包含UI目录，如果有则按Sprite导入。
            if (assetPath.ToUpper().Contains("/UI/"))
            {
                TextureImporter textureImporter = (TextureImporter)assetImporter;
                // 已有导入设置时保留用户手动调整
                if (!textureImporter.importSettingsMissing)
                {
                    return;
                }

                string fileName = Path.GetFileName(assetPath);
                
                int width;
                int height;
                Texture2D tempTexture = null;
                try
                {
                    byte[] fileData = File.ReadAllBytes(Path.GetFullPath(assetPath));
                    tempTexture = new Texture2D(2, 2);
                    if (!tempTexture.LoadImage(fileData))
                    {
                        Debug.LogError($"无法读取 UI 图片尺寸：{assetPath}");
                        return;
                    }
                    width = tempTexture.width;
                    height = tempTexture.height;
                }
                catch (Exception exception)
                {
                    Debug.LogError($"读取 UI 图片失败：{assetPath}，原因：{exception.Message}");
                    return;
                }
                finally
                {
                    if (tempTexture) UnityEngine.Object.DestroyImmediate(tempTexture);
                }

                int maxSize = Math.Max(width,height);
                switch (maxSize)
                {
                    case < 50:
                        maxSize = 32;
                        break;
                    case < 100:
                        maxSize = 64;
                        break;
                    case < 200:
                        maxSize = 128;
                        break;
                    case < 350:
                        maxSize = 256;
                        break;
                    case < 700:
                        maxSize = 512;
                        break;
                    case < 1500:
                        maxSize = 1024;
                        break;
                    case < 2500:
                        maxSize = 2048;
                        break;
                    default:
                        maxSize = 2048;
                        Debug.LogWarning($"UI 图片 {assetPath} 的源尺寸为 {width}×{height}，导入尺寸上限设为 {maxSize}。");
                        break;
                }

                textureImporter.textureType = TextureImporterType.Sprite;
                textureImporter.spriteImportMode = SpriteImportMode.Single;
                textureImporter.alphaIsTransparency = true;
                textureImporter.mipmapEnabled = false;
                textureImporter.maxTextureSize = maxSize;
                Debug.Log($"自动设置图片属性:{fileName}->尺寸:{maxSize}");
            }
        }
        
        //声音导入前调用
        public void OnPreprocessAudio()
        {
            //每次更改都会调用
            return;
            AudioImporter audioImporter = (AudioImporter)assetImporter;
            string path = Application.dataPath + assetPath.Substring(6);

            FileInfo fileInfo = new FileInfo(path);

            //UI音效设置为单通道
            if (assetPath.ToUpper().Contains("UI"))
            {
                audioImporter.forceToMono = true;

                //短音效-后台加载-使声音的加载不阻塞主线程(太长的音效后台加载可能导致声音和画面不同步)---长音效同步加载(游戏可能会卡),但声音和画面是同步
                if (fileInfo.Length < 100 * 1024)
                {
                    audioImporter.loadInBackground = true;
                }

                //环境音，一般手机项目都不勾选的
                audioImporter.ambisonic = false;
            }

            #region 加载方式和质量设置

            /*
             * AudioClipLoadType加载音频的方式：
             * DecompressOnLoad 表示加载完音频文件之后，无压缩的释放到内存内，这样做的好处是播放的时候无需解压，速度快，减少CPU的开销，坏处是占用较多的内存。小于2秒的选用此选项。
             * CompressInMemory 表示加载完音频文件之后，以压缩的方式放到内存中，这样做的好处是节省了内存，坏处是播放的时候会消耗CPU进行解压处理。一般大于2秒，小于10秒选择这个选项。
             * Streaming 播放音频的时候流式加载，好处是文件不占用内存，坏处是加载的时候对IO、CPU都会有开销。我们项目一般对大于10秒的文件才会勾选此选项。
             *
             * Preload Audio Data 预加载音效数据，这个是在进入场景的时候进行预加载的，会占用内存，大于10秒的文件都不进行预加载，除非有特殊情况。
             *
             * CompressionFormat压缩格式：
             * PCM 最高质量和最大文件的方式。小于2秒的文件。
             * ADPCM 是介于PCM和Vorbis之间的压缩格式，官方推荐一些包含噪声且被多次播放的音效文件例如脚步声、打击声、武器碰撞声等可以选择，2-5秒的文件选用此选项。
             * Vorbis/Mp3 低质量的,压缩更小的文件,压缩率可以在选择了Vorbis格式之后，在Quality中进行选择，值越小，压缩越厉害，文件也越小。我们项目选择的值是：70。大于5秒的文件选择Vorbis
             *
             * 暂时选择：加载方式-> 长:Streaming 中：CompressedInMemory 短：DecompressOnLoad  原因：长音效用流模式,短音效加载放在内存中
             * 暂时选择：压缩格-> 长：PCM 中：ADPCM 短:Vorbis 原因：按质量分=长音效为背景音乐需要高质量,短音效不需要高质量(备用按大小分：长音效用低质量，短音效用高质量,大的需要压缩)
             */

            //2秒钟(00.02)音效长度23337  23337/1024=22.8  1秒=10左右
            //长音效(背景)--20秒
            if (fileInfo.Length > 200 * 1024)
            {
                AudioImporterSampleSettings defaultSetting = audioImporter.defaultSampleSettings;
                if (defaultSetting.loadType != AudioClipLoadType.Streaming ||
                    defaultSetting.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    defaultSetting.loadType = AudioClipLoadType.Streaming;
                    defaultSetting.compressionFormat = AudioCompressionFormat.Vorbis;
                    defaultSetting.quality = 70;

                    audioImporter.defaultSampleSettings = defaultSetting;
                }
            }
            //较长音效--10秒
            else if (fileInfo.Length > 100 * 1024)
            {
                AudioImporterSampleSettings defaultSetting = audioImporter.defaultSampleSettings;
                if (defaultSetting.loadType != AudioClipLoadType.CompressedInMemory ||
                    defaultSetting.compressionFormat != AudioCompressionFormat.ADPCM)
                {
                    defaultSetting.loadType = AudioClipLoadType.CompressedInMemory;
                    defaultSetting.compressionFormat = AudioCompressionFormat.ADPCM;
                    audioImporter.defaultSampleSettings = defaultSetting;
                }
            }
            else //短音效
            {
                AudioImporterSampleSettings defaultSetting = audioImporter.defaultSampleSettings;
                if (defaultSetting.loadType != AudioClipLoadType.DecompressOnLoad ||
                    defaultSetting.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    defaultSetting.loadType = AudioClipLoadType.DecompressOnLoad;
                    defaultSetting.compressionFormat = AudioCompressionFormat.Vorbis;
                    defaultSetting.quality = 70;
                    audioImporter.defaultSampleSettings = defaultSetting;
                }
            }

            #endregion
        }

        //声音导入后调用
        public void OnPostprocessAudio(AudioClip clip)
        {
        }

        #endregion
    }

    #endregion

    #region 编辑器创建物体扩展

    public static partial class EditorAutoTools
    {
        [MenuItem(SettingInfo.YangToolUIPath + "YangImage")]
        static void CreatImage()
        {
            if (Selection.activeTransform)
            {
                if (Selection.activeTransform.GetComponentInParent<Canvas>())
                {
                    GameObject go = new GameObject("Image", typeof(Image));
                    go.transform.SetParent(Selection.activeTransform);
                    go.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
                    go.GetComponent<Image>().raycastTarget = false;
                }
            }
        }

        [MenuItem(SettingInfo.YangToolUIPath + "YangText")]
        static void CreatText()
        {
            if (Selection.activeTransform)
            {
                if (Selection.activeTransform.GetComponentInParent<Canvas>())
                {
                    GameObject go = new GameObject("Text", typeof(Text));
                    go.transform.SetParent(Selection.activeTransform);
                    go.GetComponent<RectTransform>().sizeDelta = new Vector2(120, 30);
                    go.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);

                    Text script = go.GetComponent<Text>();
                    script.text = "Text";
                    //script.font = AssetDatabase.LoadAssetAtPath<Font>("Assets//Fonts/KANKIN.TTF");   // 默认字体
                    script.fontSize = 20;
                    script.lineSpacing = 1.05f;
                    script.alignment = TextAnchor.MiddleCenter;
                    script.color = Color.black;
                    script.raycastTarget = false;
                }
            }
        }
    }

    #endregion

    #region 备注

    //Process.Start(fullTablePath);C# 打开文件方法

    #endregion

    /*  移动文件夹
    /// <summary>
    /// 角色管理窗口
    /// </summary>
    public class RoleManagerWindow : EditorWindow
    {
        private Vector2 scroll;
        private const string runtimePath = "Assets/0.Game/_Bundle/Prefab_EditCreateRole";
        private const string editorPath = "Assets/GameEditor/角色编辑器/角色保存";
        private static bool moveType;//移动文件类型 true:编辑器移动到打包 false:打包移动到编辑器
        private static bool lastMoveType;
        private static bool needRefresh;
        public static string currentSelect;//当前选择角色
        public static List<string> allRoleName = new List<string>();
        /// <summary>
        /// 打开页面
        /// </summary>
        public static void OpenWindow()
        {
            GetWindow<RoleManagerWindow>("角色管理窗口");
            needRefresh = true;
            moveType = true;
            lastMoveType = moveType;
            currentSelect = null;
            Refresh();
        }
        private void OnGUI()
        {
            GUILayout.Label("选择要操作的文件");
            Texture2D editorImage = EditorGUIUtility.FindTexture("d_BuildSettings.Standalone");
            Texture2D runtimeImage = EditorGUIUtility.FindTexture("d_BuildSettings.Android");

            GUILayout.BeginHorizontal();
            moveType = GUILayout.Toggle(moveType, moveType ? editorImage : runtimeImage);
            GUILayout.BeginVertical();
            GUILayout.Label("===>");
            GUILayout.Label("===>");
            GUILayout.EndVertical();

            GUILayout.Label(moveType ? runtimeImage : editorImage);
            GUILayout.EndHorizontal();

            if (moveType)
            {
                GUILayout.Label("现在是:编辑器路径=>打包路径");
            }
            else
            {
                GUILayout.Label("现在是:打包路径=>编辑器路径");
            }

            if (lastMoveType != moveType)
            {
                needRefresh = true;
            }

            if (needRefresh)
            {
                Refresh();
            }

            if (currentSelect != null)
            {
                GUILayout.Label("当前选择角色:" + currentSelect);
            }

            //列表
            scroll = GUILayout.BeginScrollView(scroll);

            for (int i = 0; i < allRoleName.Count; i++)
            {
                var item = allRoleName[i];
                if (GUILayout.Button(allRoleName[i]))
                {
                    currentSelect = item;
                }
            }

            GUILayout.Space(10);
            GUILayout.EndScrollView();

            lastMoveType = moveType;

            if (GUILayout.Button("开始移动"))
            {
                StartMove();
            }
            GUILayout.Space(10);

            if (GUILayout.Button("关闭"))
            {
                Close();
            }
        }
        /// <summary>
        /// 刷新
        /// </summary>
        public static void Refresh()
        {
            allRoleName.Clear();

            string currentPath = moveType ? editorPath : runtimePath;//当前路径
            DirectoryInfo root = new DirectoryInfo(currentPath);
            DirectoryInfo[] dics = root.GetDirectories();

            for (int i = 0; i < dics.Length; i++)
            {
                allRoleName.Add(dics[i].Name);
            }

            currentSelect = null;
            needRefresh = false;
        }
        public static void StartMove()
        {
            if (currentSelect == null)
            {
                EditorUtility.DisplayDialog("提示", "需要选择单个角色", "确定");
                return;
            }

            string oldPath = moveType ? editorPath : runtimePath;//当前路径
            string targtPath = moveType ? runtimePath : editorPath;//目标路径
            oldPath += "/" + currentSelect;
            targtPath += "/" + currentSelect;
            AssetDatabase.MoveAsset(oldPath, targtPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("结果", "移动完成", "确定");
            currentSelect = null;
            needRefresh = true;
        }
    }
     */
}
#endif
