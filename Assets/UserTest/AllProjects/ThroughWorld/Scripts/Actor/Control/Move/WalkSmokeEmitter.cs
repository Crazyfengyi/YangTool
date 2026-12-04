using UnityEngine;

/// <summary>
/// 根据角色实际移动距离在脚下发出短暂烟尘
/// </summary>
public sealed class WalkSmokeEmitter : MonoBehaviour
{
    private static readonly Color SmokeColor = new Color(0.72f, 0.78f, 0.68f, 0.42f); // 贴近环境地面的浅灰绿色
    private const float GroundCheckStartOffset = 0.3f;
    private const float GroundCheckDistance = 0.2f;

    [SerializeField, Min(0.1f)] private float stepDistance = 0.9f; // 每次烟尘所需移动距离
    [SerializeField, Min(1)] private int particlesPerStep = 3; // 每次落脚发射数量
    [SerializeField, Min(0.05f)] private float particleLifetime = 0.4f; // 烟尘粒子寿命
    [SerializeField, Min(0.01f)] private float particleSize = 0.18f; // 烟尘粒子大小

    private RoleBase role; // 当前角色
    private CapsuleCollider roleCollider; // 角色胶囊碰撞体
    private ParticleSystem smokeParticles; // 脚步烟尘粒子
    private Vector3 previousPosition; // 上一帧角色位置
    private float travelledDistance; // 当前脚步周期累计位移
    private readonly RaycastHit[] groundHits = new RaycastHit[8]; // 接地检测结果缓存

    /// <summary>
    /// 缓存角色移动组件并初始化可复用粒子系统
    /// </summary>
    private void Awake()
    {
        role = GetComponentInParent<RoleBase>();
        if (role != null)
        {
            roleCollider = role.GetComponent<CapsuleCollider>();
        }

        smokeParticles = GetComponentInChildren<ParticleSystem>(true);
        if (role == null || smokeParticles == null)
        {
            enabled = false;
            return;
        }

        ParticleSystem.MainModule main = smokeParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startLifetime = particleLifetime;
        main.startSize = particleSize;
        main.startSpeed = 0.2f;
        main.startColor = SmokeColor;

        ParticleSystem.EmissionModule emission = smokeParticles.emission;
        emission.enabled = false;
        smokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        previousPosition = role.transform.position;
    }

    /// <summary>
    /// 启用角色时恢复粒子系统并重置移动采样起点
    /// </summary>
    private void OnEnable()
    {
        if (role == null || smokeParticles == null)
        {
            return;
        }

        previousPosition = role.transform.position;
        travelledDistance = 0;
        smokeParticles.Play(true);
    }


    /// <summary>
    /// 在角色移动且接地时按移动距离发出烟尘
    /// </summary>
    private void LateUpdate()
    {
        if (role == null || smokeParticles == null || !role.isActiveAndEnabled)
        {
            return;
        }

        Vector3 currentPosition = role.transform.position;
        Vector3 movement = currentPosition - previousPosition;
        previousPosition = currentPosition;

        if (!TryGetGroundPoint(out Vector3 groundPoint))
        {
            travelledDistance = 0;
            return;
        }

        movement.y = 0;
        travelledDistance += movement.magnitude;
        if (travelledDistance < stepDistance)
        {
            return;
        }

        travelledDistance %= stepDistance;
        UpdateSmokePosition(groundPoint);
        smokeParticles.Emit(particlesPerStep);
    }

    /// <summary>
    /// 从角色脚下检测地面并忽略角色自身碰撞体
    /// </summary>
    private bool TryGetGroundPoint(out Vector3 groundPoint)
    {
        groundPoint = default;
        float bottom = roleCollider != null ? roleCollider.bounds.min.y : role.transform.position.y;
        Vector3 origin = new Vector3(role.transform.position.x, bottom + GroundCheckStartOffset, role.transform.position.z);
        int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits,
            GroundCheckStartOffset + GroundCheckDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float nearestDistance = float.PositiveInfinity;
        bool foundGround = false;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = groundHits[i].collider;
            if (hitCollider == null || hitCollider.transform == role.transform || hitCollider.transform.IsChildOf(role.transform))
            {
                continue;
            }

            if (groundHits[i].distance >= nearestDistance) continue;
            nearestDistance = groundHits[i].distance;
            groundPoint = groundHits[i].point;
            foundGround = true;
        }

        return foundGround;
    }

    /// <summary>
    /// 将发射位置贴合地面命中点
    /// </summary>
    private void UpdateSmokePosition(Vector3 groundPoint)
    {
        transform.position = new Vector3(role.transform.position.x, groundPoint.y + 0.02f, role.transform.position.z);
    }

    /// <summary>
    /// 停用角色时清理残留烟尘并重置步距
    /// </summary>
    private void OnDisable()
    {
        travelledDistance = 0;
        if (smokeParticles != null)
        {
            smokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
