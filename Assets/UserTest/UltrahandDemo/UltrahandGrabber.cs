using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Ultrahand.Demo
{
    /// <summary>
    /// 抓持零件并驱动当前装配体
    /// </summary>
    public sealed class UltrahandGrabber : MonoBehaviour
    {
        private const float AimRange = 24f; // 瞄准距离
        private const float MinHold = 2.5f; // 最近抓持距离
        private const float MaxHold = 18f; // 最远抓持距离
        private const float FollowGain = 12f; // 速度追踪增益
        private static readonly Color HoverColor = new(0.4f, 0.8f, 1f); // 瞄准高亮
        private static readonly Color HeldColor = new(1f, 0.76f, 0.34f); // 抓取高亮
        private static readonly Color ReadyColor = new(0.29f, 1f, 0.72f); // 粘接高亮

        [SerializeField] private UltrahandAssembly world; // 拼装状态
        [SerializeField] private Camera view; // 准星相机
        [SerializeField] private Transform player; // 角色碰撞体所属节点
        [SerializeField] private LineRenderer preview; // 接点预览线
        [SerializeField] private Transform previewFrom; // 抓取侧标记点
        [SerializeField] private Transform previewTo; // 目标侧标记点
        private readonly UltrahandSnap snap = new(); // 接点搜索器
        private readonly List<UltrahandPart> held = new(); // 抓持侧装配体
        private readonly List<UltrahandPart> inspected = new(); // HUD 连通查询缓存
        private readonly List<BodyTarget> driven = new(); // 刚体和目标位姿
        private readonly HashSet<Rigidbody> unique = new(); // 复合刚体去重
        private UltrahandPart selected; // 抓取的根零件
        private UltrahandPart highlighted; // 当前高亮零件
        private bool highlightedWhileHeld; // 当前高亮是否用于抓持
        private UltrahandPart candidateHighlight; // 当前吸附目标
        private Vector3 grabLocal; // 零件坐标中的鼠标命中点
        private Quaternion desiredRotation; // 零件期望朝向
        private float distance; // 抓持目标距离
        private int revision; // 已同步接点版本
        private UltrahandSnap.Contact contact; // 当前用于可视化的候选点对

        internal bool Teleport { get; set; }
        internal bool SnapRotation { get; set; } = true;
        internal bool PreviewEnabled { get; set; } = true;
        internal bool DriveAll { get; private set; } = true;
        internal UltrahandPart Aimed { get; private set; }
        internal UltrahandPart ActivePart => selected ? selected : Aimed;
        internal bool IsHolding => selected;
        internal bool HasCandidate => candidateHighlight;
        internal int ActiveCount
        {
            get
            {
                world.Collect(ActivePart, inspected);
                return inspected.Count;
            }
        }

        /// <summary>
        /// 保存刚体相对抓持零件的初始位姿
        /// </summary>
        private struct BodyTarget
        {
            internal Rigidbody Body; // 受驱动刚体
            internal Vector3 Position; // 局部偏移
            internal Quaternion Rotation; // 局部朝向
        }

        #region 抓取与操作

        /// <summary>
        /// 更新准星拾取和吸附预览
        /// </summary>
        internal void Inspect(bool active)
        {
            Aimed = active && TryAim(out RaycastHit hit) && hit.collider.TryGetComponent(out UltrahandPart part)
                ? part : null;
            SetSelectionHighlight();
            bool valid = selected && active && PreviewEnabled && snap.TryFind(world, held, out contact);
            UltrahandPart candidate = valid ? contact.B : null;
            if (candidate != candidateHighlight)
            {
                if (candidateHighlight)
                    candidateHighlight.SetHighlight(null);
                candidateHighlight = candidate;
                if (candidate)
                    candidate.SetHighlight(ReadyColor);
            }

            ShowPreview(valid);
        }

        /// <summary>
        /// 保留当前瞄准供解锁鼠标后的动力按钮使用
        /// </summary>
        internal void HidePreview()
        {
            ShowPreview(false);
            if (candidateHighlight)
                candidateHighlight.SetHighlight(null);
            candidateHighlight = null;
        }

        /// <summary>
        /// 处理左键抓取或尝试连接
        /// </summary>
        internal string Primary()
        {
            if (selected)
            {
                if (PreviewEnabled && snap.TryFind(world, held, out UltrahandSnap.Contact target))
                {
                    unique.Clear();
                    foreach (UltrahandPart part in held)
                    {
                        Rigidbody body = part.Body;
                        if (unique.Add(body))
                        {
                            body.position += target.Shift;
                            body.linearVelocity = target.B.Body.GetPointVelocity(body.worldCenterOfMass);
                            body.angularVelocity = target.B.Body.angularVelocity;
                        }
                    }

                    Physics.SyncTransforms();
                    Release();
                    return world.Connect(target.A, target.B, target.To) ? "已连接" : "已放下";
                }

                Release();
                return "已放下";
            }

            if (!TryAim(out RaycastHit hit) || !hit.collider.TryGetComponent(out selected))
                return null;

            grabLocal = selected.transform.InverseTransformPoint(hit.point);
            desiredRotation = selected.transform.rotation;
            distance = Mathf.Clamp(hit.distance, MinHold, MaxHold);
            RefreshTargets();
            SetSelectionHighlight();
            return "已抓取 " + selected.name;
        }

        /// <summary>
        /// 停止抓持并恢复重力
        /// </summary>
        internal void Release()
        {
            StopDriving();
            selected = null;
            held.Clear();
            HidePreview();
            SetSelectionHighlight();
        }

        /// <summary>
        /// 指定是否主动跟踪装配体内的所有刚体
        /// </summary>
        internal void ToggleDriveAll()
        {
            DriveAll = !DriveAll;
            if (selected)
                RefreshTargets();
        }

        /// <summary>
        /// 拆下选中的零件并重新计算抓持目标
        /// </summary>
        internal int Detach()
        {
            if (!selected)
                return 0;

            StopDriving();
            int count = world.Detach(selected);
            RefreshTargets();
            return count;
        }

        /// <summary>
        /// 缩短或拉长抓持距离
        /// </summary>
        internal void Zoom(float steps)
        {
            distance = Mathf.Clamp(distance + steps * 0.7f, MinHold, MaxHold);
        }

        /// <summary>
        /// 绕世界竖轴和视角横轴旋转抓持零件
        /// </summary>
        internal void Turn(float yaw, float pitch)
        {
            if (!selected || (yaw == 0f && pitch == 0f))
                return;

            Vector3 right = player.right;
            if (SnapRotation)
            {
                Vector3 angles = desiredRotation.eulerAngles;
                desiredRotation = Quaternion.Euler(SnapAngle(angles.x), SnapAngle(angles.y), SnapAngle(angles.z));
                right = Quaternion.AngleAxis(SnapAngle(player.eulerAngles.y), Vector3.up) * Vector3.right;
            }

            desiredRotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                              Quaternion.AngleAxis(pitch, right) * desiredRotation;
        }

        /// <summary>
        /// 计算最近的四十五度角
        /// </summary>
        private static float SnapAngle(float angle) => Mathf.Round(angle / 45f) * 45f;

        /// <summary>
        /// 由相机射线取得最先碰到的场地表面
        /// </summary>
        private bool TryAim(out RaycastHit hit)
        {
            return Physics.Raycast(view.transform.position, view.transform.forward, out hit, AimRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        #endregion

        #region 刚体驱动与预览

        /// <summary>
        /// 记录抓持零件到各个受驱动刚体的变换
        /// </summary>
        private void RefreshTargets()
        {
            StopDriving();
            world.Collect(selected, held);
            revision = world.Revision;
            Transform origin = selected.transform;
            Quaternion inverse = Quaternion.Inverse(origin.rotation);
            unique.Clear();
            foreach (UltrahandPart part in held)
            {
                Rigidbody body = part.Body;
                if ((!DriveAll && body != selected.Body) || !unique.Add(body))
                    continue;

                body.useGravity = false;
                body.WakeUp();
                driven.Add(new BodyTarget
                {
                    Body = body,
                    Position = origin.InverseTransformPoint(body.position),
                    Rotation = inverse * body.rotation
                });
            }
        }

        /// <summary>
        /// 恢复仍然有效的受驱动刚体的重力
        /// </summary>
        private void StopDriving()
        {
            foreach (BodyTarget target in driven)
                if (target.Body)
                    target.Body.useGravity = true;
            driven.Clear();
        }

        /// <summary>
        /// 在物理步内更新每个目标刚体的位置和朝向
        /// </summary>
        private void FixedUpdate()
        {
            if (!selected)
                return;

            if (revision != world.Revision)
                RefreshTargets();

            Transform cameraPose = view.transform;
            Vector3 point = cameraPose.position + cameraPose.forward * distance;
            Vector3 origin = point - desiredRotation * grabLocal;
            foreach (BodyTarget target in driven)
            {
                Vector3 position = origin + desiredRotation * target.Position;
                Quaternion rotation = desiredRotation * target.Rotation;
                Rigidbody body = target.Body;
                if (Teleport)
                {
                    body.position = position;
                    body.rotation = rotation;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    continue;
                }

                body.linearVelocity = Vector3.ClampMagnitude((position - body.position) * FollowGain, 12f);
                Quaternion delta = rotation * Quaternion.Inverse(body.rotation);
                delta.ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > 180f)
                    angle -= 360f;
                body.angularVelocity = Mathf.Abs(angle) < 0.01f ? Vector3.zero :
                    axis * Mathf.Clamp(angle * Mathf.Deg2Rad * FollowGain, -13f, 13f);
            }
        }

        /// <summary>
        /// 同步抓持或悬停高亮
        /// </summary>
        private void SetSelectionHighlight()
        {
            UltrahandPart active = ActivePart;
            bool isHeld = selected;
            if (highlighted == active && highlightedWhileHeld == isHeld)
                return;

            if (highlighted && highlighted != active)
                highlighted.SetHighlight(null);
            highlighted = active;
            highlightedWhileHeld = isHeld;
            if (highlighted)
                highlighted.SetHighlight(isHeld ? HeldColor : HoverColor);
        }

        /// <summary>
        /// 绘制两个接点及连线
        /// </summary>
        private void ShowPreview(bool visible)
        {
            preview.enabled = visible;
            previewFrom.gameObject.SetActive(visible);
            previewTo.gameObject.SetActive(visible);
            if (!visible)
                return;

            preview.SetPosition(0, contact.From);
            preview.SetPosition(1, contact.To);
            previewFrom.position = contact.From;
            previewTo.position = contact.To;
        }

        #endregion
    }
}
