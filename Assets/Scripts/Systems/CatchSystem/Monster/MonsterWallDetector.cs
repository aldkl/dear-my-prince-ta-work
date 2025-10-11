using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using AudioType = FMODPlus.AudioType;

public class MonsterWallDetector : MonoBehaviour
{
    public HashSet<Collider> currentHitColliders = new();
    private bool isAgainstWall;
    private CatchableMonster monster;

    public Action OnWallHit;
    public Action OnWallSlide;
    private CatchMonsterSO param;
    private float wallContactTime;

    private Vector3 wallNormal;
    public Action<Collision> OnTrigger { get; set; }
    public Action<Collider> OnExit { get; set; }

    /// <summary>
    ///     상태 초기화
    /// </summary>
    public void Reset()
    {
        isAgainstWall = false;
        wallContactTime = 0f;
        currentHitColliders.Clear();
    }

    /// <summary>
    ///     벽 충돌 시작 처리
    /// </summary>
    private void OnCollisionEnter(Collision collision)
    {
        if (ShouldIgnoreCollision(collision)) return;

        ProcessWallCollision(collision);

        var collider = collision.collider;
        if (!currentHitColliders.Contains(collider))
        {
            currentHitColliders.Add(collider);
            OnTrigger?.Invoke(collision);
        }

        OnWallHit?.Invoke();
    }

    /// <summary>
    ///     벽에서 분리 처리
    /// </summary>
    private void OnCollisionExit(Collision collision)
    {
        var collider = collision.collider;
        if (currentHitColliders.Contains(collider))
        {
            currentHitColliders.Remove(collider);
            OnExit?.Invoke(collider);
        }

        if (currentHitColliders.Count == 0)
        {
            isAgainstWall = false;
            wallContactTime = 0f;
        }
    }

    /// <summary>
    ///     벽과의 지속적인 접촉 처리
    /// </summary>
    private void OnCollisionStay(Collision collision)
    {
        if (ShouldIgnoreCollision(collision)) return;

        isAgainstWall = true;
        wallNormal = collision.contacts[0].normal;
        wallContactTime += Time.deltaTime;

        OnWallSlide?.Invoke();
    }

    public bool IsAgainstWall()
    {
        return isAgainstWall;
    }

    public Vector3 GetWallNormal()
    {
        return wallNormal;
    }

    public LayerMask GetIgnoredLayer()
    {
        return param.IgnoreLayer;
    }

    /// <summary>
    ///     ScriptableObject 매개변수 설정
    /// </summary>
    public void SetSO(CatchMonsterSO newParameters)
    {
        param = newParameters;
    }

    public CatchMonsterSO GetParam()
    {
        return param;
    }

    /// <summary>
    ///     몬스터와 콜백 초기화
    /// </summary>
    public void Initialize(CatchableMonster monster)
    {
        this.monster = monster;
        OnTrigger = OnCollisionEnter;
        OnExit = OnExitHit;
    }

    private void OnExitHit(Collider collider)
    {
        // do nothing
    }

    /// <summary>
    ///     충돌을 무시해야 하는지 확인
    /// </summary>
    private bool ShouldIgnoreCollision(Collision collision)
    {
        if (monster.GetCurrentState() == MonsterCatchState.None)
            return false;
        var collider = collision.collider;
        return collider.isTrigger ||
               collider.gameObject == gameObject ||
               (param.IgnoreLayer.value & (1 << collider.gameObject.layer)) != 0;
    }

    private void ProcessWallCollision(Collision collision)
    {
        var rigidbody = monster.GetRigidbody();
        var velocity = rigidbody.linearVelocity;
        var speed = velocity.magnitude;
        var positionBasedSpeed = monster.MovementTracker.GetSpeed();
        if (monster.GetCurrentState() == MonsterCatchState.None && speed < 10f)
            return;
        
        isAgainstWall = true;
        wallNormal = collision.contacts[0].normal;

        var intensity = param.GetCollisionIntensity(speed);

        if (positionBasedSpeed > param.ShakeThreshold)
        {
            // Apply gradual braking over multiple frames
            ApplyGradualBraking(rigidbody, velocity).Forget();
            HandleCollisionDamage(velocity, intensity);
            HandleWallBreaking(collision, intensity);
            PlayCollisionEffects(collision, intensity);
        }
    }

    private async UniTask ApplyGradualBraking(Rigidbody rigidbody, Vector3 initialVelocity)
    {
        const int brakingFrames = 10; // Number of frames to apply braking
        const float brakingStrength = 0.85f; // Velocity reduction factor per frame

        for (var frame = 0; frame < brakingFrames; frame++)
        {
            if (rigidbody == null) break;

            var currentVelocity = rigidbody.linearVelocity;
            var reducedVelocity = currentVelocity * brakingStrength;
            rigidbody.linearVelocity = reducedVelocity;

            // If velocity is low enough, stop braking early
            if (currentVelocity.magnitude < 0.1f) break;

            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
        }
    }

    private void HandleCollisionDamage(Vector3 velocity, CollisionIntensity intensity)
    {
        switch (monster.GetCurrentState())
        {
            case MonsterCatchState.Shaking:
                monster.DamageHandler.HandleShakingOnWall(velocity, intensity);
                break;
            case MonsterCatchState.Dragging:
                monster.DamageHandler.HandleDraggingOnWall(velocity, intensity);
                break;
            case MonsterCatchState.Throwing:
                monster.ThrowHandler.applyThrowDamage?.Invoke((int)velocity.magnitude, intensity);
                break;
        }
    }

    private void HandleWallBreaking(Collision collision, CollisionIntensity intensity)
    {
        var breakWall = collision.transform.GetComponent<BreakWall>();
        breakWall?.HitBreakWall(intensity);
    }

    private void PlayCollisionEffects(Collision collision, CollisionIntensity intensity)
    {
        var contactPoint = collision.contacts[0].point;
        var effectPosition = Vector3.Lerp(contactPoint, transform.position + Vector3.back * 2f, 0.3f);

        // Screen shake
        ParticleManager.Instance.ShakeWhenParticle(0.2f);

        // Visual effects
        ParticleManager.Instance.PlayParticleAsync("crack", effectPosition,
            Quaternion.LookRotation(-wallNormal), changeRotation: true).Forget();
        ParticleManager.Instance.PlayParticleAsync("smoke", effectPosition).Forget();

        // Audio effect
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch/SFX_PC_Catch_Shaking", AudioType.SFX, transform.position);
    }

    /// <summary>
    ///     벽에서 멀어지는 방향으로 이동 중인지 확인
    /// </summary>
    public bool IsMovingAwayFromWall(Vector3 moveDirection)
    {
        if (!isAgainstWall) return false;

        var dotProduct = Vector3.Dot(moveDirection, wallNormal);
        return dotProduct > param.WallEscapeAngleThreshold;
    }

    /// <summary>
    ///     드래그 해제 조건 확인
    /// </summary>
    public bool CheckDragReleaseCondition(Vector3 moveDirection)
    {
        if (!isAgainstWall) return false;

        var angle = Vector3.Angle(moveDirection, wallNormal);
        if (angle < 45f)
        {
            var oppositeMagnitude = Vector3.Dot(moveDirection, wallNormal) * moveDirection.magnitude;
            return oppositeMagnitude > param.DragThreshold;
        }

        return false;
    }
}