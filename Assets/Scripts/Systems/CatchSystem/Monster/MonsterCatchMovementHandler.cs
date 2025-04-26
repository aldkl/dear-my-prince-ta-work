using System;
using UnityEngine;
using System.Collections;
using LogSystem;


public class MonsterCatchMovementHandler : MonoBehaviour
{
    private CatchMonsterSO param;
    
    private Rigidbody rb;
    private Collider monsterCollider;
    private MonsterWallDetector wallDetector;
    private MovementTracker movementTracker;
    private CatchableMonster monster;
    private Vector3 previousMousePosition;
    private Vector3 movementDirection;
    
    private float defaultSensitivity = 1.0f;
    private float playerSensitivity = 1.0f;
    private float lastCollisionTime;
    private float shakingIntensity;

    private enum DamageLevel { Weak, Normal, Strong }
    
    public void Initialize(CatchableMonster monster, Rigidbody rigidbody, MonsterWallDetector detector)
    {
        rb = rigidbody;
        wallDetector = detector;
        this.monster = monster;
        monsterCollider = GetComponent<Collider>();
        movementTracker = GetComponent<MovementTracker>();
        if (movementTracker == null)
        {
            movementTracker = gameObject.AddComponent<MovementTracker>();
        }
        
        ConfigurePhysics();
        ResetState();
    }
    
    public void SetSO(CatchMonsterSO newParameters)
    {
        param = newParameters;
    }
    
    private void ConfigurePhysics()
    {
        if (rb == null) return;
        
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.linearDamping = 2.0f;
        rb.mass = 0.8f;
        
        if (monsterCollider != null && monsterCollider.material == null)
        {
            PhysicsMaterial noBounceMaterial = new PhysicsMaterial("NoBounceMaterial");
            noBounceMaterial.bounciness = 0f;
            noBounceMaterial.dynamicFriction = 0.1f;
            noBounceMaterial.staticFriction = 0.1f;
            noBounceMaterial.frictionCombine = PhysicsMaterialCombine.Minimum;
            noBounceMaterial.bounceCombine = PhysicsMaterialCombine.Minimum;
            monsterCollider.material = noBounceMaterial;
        }
    }

    private void Update()
    {
        //안전코드 스턴이 몬스터와 부딪히는 것으로도 발생하는 경우를 방지
        if(!monster.IsCaught() && !monster.GetComponent<MonsterBase>().IsStun && monster.GetCurrentState() != MonsterCatchState.Throwing)
            monster.SetCurrentState(MonsterCatchState.None);
    }

    private void ResetState()
    {
        monster.SetCurrentState(MonsterCatchState.None);
        previousMousePosition = Vector3.zero;
        lastCollisionTime = -param.CollisionCooldown;
        shakingIntensity = 0f;
    }

    public void MoveTowards(Vector3 targetPosition, float speed)
    {
        if (!monster.IsCaught())
        {
            return;
        }
        
        Vector3 currentPosition = transform.position;
        Vector3 moveDirection = (targetPosition - currentPosition);
        float distance = moveDirection.magnitude;
    
        if (distance < param.MinDistanceThreshold)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }
    
        this.movementDirection = moveDirection;
        //CheckForCollisions();
        wallDetector.DetectWalls();
        if (!TryDetectMovementType(targetPosition, movementDirection))
            return;
        
        var state = monster.GetCurrentState();
        if (state == MonsterCatchState.Dragging)
            HandleDraggingVelocity(targetPosition, speed);
        else if (state == MonsterCatchState.Shaking)
            HandleNormalMovementVelocity(targetPosition, speed);
        else
        {
            DevLog.LogError("Unhandled state: " + state.ToString());
        }       
        if (wallDetector.IsAgainstWall())
        {
            HandleWallCollision();
        }
    
        LimitVelocity(speed);
        transform.position = new Vector3(transform.position.x, transform.position.y,
            Mathf.Lerp(transform.position.z, BattleController.Instance.Player.transform.position.z,
                Time.deltaTime * 10));
        previousMousePosition = targetPosition;
    }
    private void HandleDraggingVelocity(Vector3 targetPosition, float speed)
    {
        float dragFactor = param.DragDamping;
        float targetSpeed = speed * 0.8f * dragFactor;
    
        Vector3 targetVelocity = movementDirection * targetSpeed;
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVelocity, param.Acceleration * Time.deltaTime);
    }

    private void HandleNormalMovementVelocity(Vector3 targetPosition, float speed)
    {
        float targetDistance = Vector3.Distance(targetPosition, transform.position);
        
        // 거리에 따른 속도 곡선 개선 (멱함수 사용으로 더 자연스러운 감속)
        float speedMultiplier = Mathf.Clamp(Mathf.Pow(targetDistance, 0.7f), 0.1f, 1.5f);
        
        // 마우스 움직임 속도 감지
        Vector3 mouseDelta = targetPosition - previousMousePosition;
        float mouseSpeed = mouseDelta.magnitude / Time.deltaTime;
        bool isMouseMovingFast = mouseSpeed > 2.0f;
        
        // 마우스 움직임이 빠르면 더 적극적으로 따라가고, 느리면 정확하게 도달
        float adaptiveSmoothingBase = isMouseMovingFast ? 0.5f : 0.3f;
        float smoothingFactor = Mathf.Lerp(adaptiveSmoothingBase, 0.8f, Mathf.Clamp01(1.0f - targetDistance / 1.5f));
        
        // 방향 전환 가속도 개선
        float angleFactor = 1.0f;
        if (rb.linearVelocity.magnitude > 0.1f)
        {
            float angle = Vector3.Angle(rb.linearVelocity, movementDirection);
            angleFactor = Mathf.Lerp(1.0f, 2.5f, angle / 180.0f);
        }
        
        // 거리 기반 감속과 도착 부드러움 균형
        float approachDamping = Mathf.Lerp(0.4f, 1.0f, Mathf.Clamp01(targetDistance / 1.0f));
        
        // 마우스가 멈춘 상황 감지
        bool isMouseStopped = mouseSpeed < 0.1f;
        if (isMouseStopped && targetDistance < 0.5f)
        {
            speedMultiplier *= 0.7f;  // 마우스가 정지했을 때 더 부드럽게 접근
            smoothingFactor *= 1.5f;  // 더 빠르게 속도 조정
        }
        
        // 목표 지점을 지나친 경우 감지 및 처리
        bool isOvershootingTarget = Vector3.Dot(rb.linearVelocity, movementDirection) < 0 && targetDistance < 0.8f;
        if (isOvershootingTarget)
        {
            speedMultiplier *= 0.5f;
            smoothingFactor *= 2.0f;
        }
        
        Vector3 targetVelocity = movementDirection * speed * speedMultiplier * approachDamping;
        
        // 시간에 독립적인 스무딩 적용
        float timeScaledSmoothing = Mathf.Clamp01(smoothingFactor * angleFactor * Time.deltaTime * 15.0f);
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVelocity, timeScaledSmoothing);
        
        // 매우 가까운 거리에서의 추가 감속
        if (targetDistance < 0.3f)
        {
            float stopFactor = Mathf.Clamp01(targetDistance / 0.3f);
            rb.linearVelocity *= Mathf.Lerp(0.5f, 1.0f, stopFactor);
        }
    }

    private bool TryDetectMovementType(Vector3 targetPosition, Vector3 moveDir)
    {
        if (previousMousePosition == Vector3.zero)
        {
            previousMousePosition = targetPosition;
            return false;
        }
        
        Vector3 mouseDelta = targetPosition - previousMousePosition;
        float distance = mouseDelta.magnitude;
        float speed = distance / Time.deltaTime;
        
        float adjustedSpeed = speed * (defaultSensitivity / playerSensitivity);
        float rawScore = Mathf.Clamp(10 * (adjustedSpeed / (param.MaxSpeed + Mathf.Epsilon)), 0, 10);
        
        DamageLevel level = CalculateDamageLevel(rawScore);
        
        var isAgainst = wallDetector.IsAgainstWall();
        var dot = Vector3.Dot(wallDetector.GetWallNormal().normalized, moveDir.normalized);
        var isDragging = isAgainst &&  dot< 0;
        if(isDragging)
            monster.SetCurrentState(MonsterCatchState.Dragging);
        else
            monster.SetCurrentState(MonsterCatchState.Shaking);
        return true;
    }
    
    private DamageLevel CalculateDamageLevel(float score)
    {
        if (score >= 8f) return DamageLevel.Strong;
        if (score >= 5f) return DamageLevel.Normal;
        return DamageLevel.Weak;
    }
    
    private void HandleWallCollision()
    {
        Vector3 wallNormal = wallDetector.GetWallNormal();
    
        if (wallDetector.IsMovingAwayFromWall(rb.linearVelocity.normalized))
        {
            return;
        }
    
        Vector3 currentVelocity = rb.linearVelocity;
    
        if (Vector3.Dot(currentVelocity, wallNormal) < 0)
        {
            Vector3 slidingVelocity = currentVelocity - Vector3.Dot(currentVelocity, wallNormal) * wallNormal;
            slidingVelocity *= param.WallSlideDamping;
        
            rb.linearVelocity = slidingVelocity;
        
            if (slidingVelocity.magnitude > 0.1f)
            {
                wallDetector.OnWallSlide?.Invoke();
            }
        }
    
        Vector3 bounceDirection = wallNormal * param.WallAvoidanceForce * 0.5f;
        rb.linearVelocity += bounceDirection;
    }
    
    private void CheckForCollisions()
    {
        if (Time.time - lastCollisionTime < param.CollisionCooldown) return;
        
        Collider[] colliders = Physics.OverlapSphere(transform.position, monsterCollider.bounds.extents.magnitude + 0.1f);
        
        foreach (var collider in colliders)
        {
            if (collider.gameObject == gameObject) continue;
            if (collider.isTrigger) continue;
            
            if (collider.gameObject.layer == LayerMask.NameToLayer("Monster"))
            {
                MonsterHealth health = collider.GetComponent<MonsterHealth>();
                if (health != null)
                {
                    Vector3 direction = (collider.transform.position - transform.position).normalized;
                    float pushForce = GetPushForce(movementTracker.GetSpeed());
                    
                    health.TakeDamage(param.CollisionDamage);
                    
                    Rigidbody targetRb = collider.GetComponent<Rigidbody>();
                    if (targetRb != null)
                    {
                        targetRb.AddForce(direction * pushForce, ForceMode.Impulse);
                    }
                    
                    lastCollisionTime = Time.time;
                }
            }
        }
    }
    
    private float GetPushForce(float speed)
    {
        float rawScore = Mathf.Clamp(10 * (speed / param.MaxSpeed), 0, 10);
        DamageLevel level = CalculateDamageLevel(rawScore);
        
        switch (level)
        {
            case DamageLevel.Strong: return param.StrongPushForce;
            case DamageLevel.Normal: return param.NormalPushForce;
            default: return param.WeakPushForce;
        }
    }
    
    private void LimitVelocity(float speed)
    {
        if (rb.linearVelocity.magnitude > speed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * speed;
        }
    }
    
    public void SetSensitivity(float defaultSens, float playerSens)
    {
        defaultSensitivity = defaultSens;
        playerSensitivity = playerSens;
    }
}