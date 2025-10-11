using System;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;
using UnityEngine.Rendering;
using AudioType = FMODPlus.AudioType;

public class MonsterCatchMovementHandler : MonoBehaviour
{
    private readonly float maxTensionAccumulator = 2.0f;
    private readonly float tensionThreshold = 1.6f;
    private CapsuleTrigger capsuleTrigger;
    private float defaultSensitivity = 1.0f;
    private LayerMask groundLayerMask = 1 << 0; // Default layer

    // 장력 사출 시스템 관련 변수
    private bool isSlowMotion;
    private float lastCollisionTime;

    private CatchableMonster monster;
    private Collider monsterCollider;
    private Vector3 movementDirection;
    private MovementTracker movementTracker;
    private CatchMonsterSO param;
    private Player player;
    private float playerSensitivity = 1.0f;
    private Vector3 previousMousePosition;

    private Rigidbody rb;

    private float shakingIntensity;
    private readonly float slowMotionFactor = 0.03f;
    private Vector3 springAnchorPoint;
    private float tensionAccumulator;
    private readonly float tensionBuildupRate = 1.0f;

    // 궤적 표시 관련 변수
    private LineRenderer trajectoryLine;
    private int trajectoryPoints = 30;
    private float trajectoryTimeStep = 0.1f;
    private MonsterWallDetector wallDetector;
    private bool wasMonsterCaught;

    private async void Start()
    {
        try
        {
            capsuleTrigger = GetComponentInChildren<CapsuleTrigger>();
            player = await BattleController.Instance.GetPlayer();
            SetupTrajectoryLine();
        }
        catch (Exception e)
        {
            DevLog.LogError(e);
        }
    }

    private void Update()
    {
        HandleInput();


        var isCatching = monster.IsCaught();


        // 몬스터를 놓는 순간 한 번만 발사 처리
        if (wasMonsterCaught && !isCatching) LaunchWithAccumulatedTension();

        if (!isCatching)
            tensionAccumulator = 0;


        //안전코드 스턴이 몬스터와 부딪히는 것으로도 발생하는 경우를 방지
        if (!monster.IsCaught() && !monster.GetComponent<MonsterBase>().IsStun &&
            monster.GetCurrentState() != MonsterCatchState.Throwing)
            monster.SetCurrentState(MonsterCatchState.None);

        if (isSlowMotion && isCatching)
        {
            AccumulateTension();
            UpdateTrajectoryLine();
        }
        else
        {
            HideTrajectoryLine();
        }

        // 현재 상태 저장
        wasMonsterCaught = isCatching;
    }

    /// <summary>
    ///     입력을 처리하여 슬로우 모션과 장력 축적을 관리합니다
    /// </summary>
    private void HandleInput()
    {
        // 몬스터가 캐치되지 않은 상태에서는 슬로우 모션 비활성화
        if (!monster.IsCaught() && isSlowMotion)
        {
            isSlowMotion = false;
            GameConfig.Inst.StopContinuousHitLag();
            return;
        }

        // 몬스터가 캐치된 상태에서만 Control 키 입력 처리
        if (monster.IsCaught())
        {
            if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl))
            {
                isSlowMotion = true;
                GameConfig.Inst.StartContinuousHitLag(0.5f);
            }

            if (Input.GetKeyUp(KeyCode.LeftControl) || Input.GetKeyUp(KeyCode.RightControl))
            {
                isSlowMotion = false;
                GameConfig.Inst.StopContinuousHitLag();

                // 먼저 발사하고 나서 캐치 해제
                LaunchWithAccumulatedTension();

                // 약간의 지연 후 캐치 해제 (발사가 완료된 후)
                if (monster.IsCaught()) CatchManager.Instance.EndCatch(true);
            }
        }
    }

    /// <summary>
    ///     시간에 따라 장력을 축적합니다
    /// </summary>
    private void AccumulateTension()
    {
        tensionAccumulator += tensionBuildupRate * Time.deltaTime;
        tensionAccumulator = Mathf.Min(tensionAccumulator, maxTensionAccumulator);
    }

    /// <summary>
    ///     궤적 표시용 LineRenderer를 설정합니다
    /// </summary>
    private void SetupTrajectoryLine()
    {
        var trajectoryObj = new GameObject("TrajectoryLine");
        trajectoryObj.transform.SetParent(transform);

        trajectoryLine = trajectoryObj.AddComponent<LineRenderer>();

        // URP에 맞는 쉐이더 사용
        trajectoryLine.material = new Material(Shader.Find("Sprites/Default"));
        trajectoryLine.material.color = new Color(1f, 0.5f, 0f, 0.8f); // 주황색

        // LineRenderer 기본 설정
        trajectoryLine.startWidth = 0.1f;
        trajectoryLine.endWidth = 0.05f;
        trajectoryLine.positionCount = 0;
        trajectoryLine.useWorldSpace = true;
        trajectoryLine.sortingOrder = 100; // 다른 오브젝트 위에 표시

        // 그림자 비활성화
        trajectoryLine.shadowCastingMode = ShadowCastingMode.Off;
        trajectoryLine.receiveShadows = false;

        trajectoryLine.enabled = false;
    }

    /// <summary>
    ///     발사 궤적을 계산하고 표시합니다
    /// </summary>
    private void UpdateTrajectoryLine()
    {
        if (trajectoryLine == null)
        {
            DevLog.LogWarning("Trajectory line is null");
            return;
        }

        if (tensionAccumulator <= 0.3f)
        {
            HideTrajectoryLine();
            return;
        }

        var startPos = transform.position;
        var targetDirection = (springAnchorPoint - startPos).normalized;

        // 최대 길이 제한 적용
        var maxLineLength = 5.0f; // 최대 줄 길이 설정
        var actualDistance = Vector3.Distance(startPos, springAnchorPoint);
        var clampedDistance = Mathf.Min(actualDistance, maxLineLength);

        var endPos = startPos + targetDirection * clampedDistance;

        // 최소한의 라인 설정
        trajectoryLine.positionCount = 2;
        trajectoryLine.SetPosition(0, startPos);
        trajectoryLine.SetPosition(1, endPos);

        // 장력에 따른 색상 변화
        var tensionColor = Color.Lerp(Color.yellow, Color.red, tensionAccumulator / maxTensionAccumulator);
        trajectoryLine.material.color = tensionColor;

        trajectoryLine.enabled = true;
    }

    /// <summary>
    ///     궤적 라인을 숨깁니다
    /// </summary>
    private void HideTrajectoryLine()
    {
        if (trajectoryLine != null) trajectoryLine.enabled = false;
    }

    /// <summary>
    ///     축적된 장력으로 몬스터를 발사합니다
    /// </summary>
    /// <summary>
    ///     축적된 장력으로 몬스터를 발사합니다
    /// </summary>
    private void LaunchWithAccumulatedTension()
    {
        // 장력이 0.3 이상이면 발사 (기존 1.6에서 대폭 낮춤)
        if (tensionAccumulator > 0.3f)
        {
            capsuleTrigger.IncreaseColliderSize(1.5f);
            DelayUtils.DelaySeconds(0.5f, () => capsuleTrigger.ResetColliderSize()).Forget();
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            // 발사 방향은 앵커 포인트 방향으로 수정 (마우스 방향으로 발사)
            var launchDirection = (springAnchorPoint - transform.position).normalized;

            // Z축 성분 제거 (XY 평면으로 제한)
            launchDirection.z = 0f;
            launchDirection = launchDirection.normalized;

            // 실제 거리와 최대 허용 거리를 고려한 거리 비율 계산
            var maxLineLength = 5.0f; // UpdateTrajectoryLine과 동일한 값 사용
            var actualDistance = Vector3.Distance(transform.position, springAnchorPoint);
            var clampedDistance = Mathf.Min(actualDistance, maxLineLength);
            var distanceRatio = clampedDistance / maxLineLength; // 0.0 ~ 1.0 범위

            // 장력에 비례한 발사 속도 계산
            var tensionMultiplier = Mathf.Lerp(1.0f, 1.5f, tensionAccumulator / maxTensionAccumulator);

            // 거리 비율을 속도에 반영 (최소 20% 속도는 보장)
            var distanceSpeedMultiplier = Mathf.Lerp(0.2f, 1.0f, distanceRatio);
            var launchSpeed = param.MaxSpeed * tensionMultiplier * distanceSpeedMultiplier;

            // 발사 속도 적용 (Z축 성분 확실히 0으로 설정)
            var launchVelocity = launchDirection * launchSpeed;
            launchVelocity.z = 0f;
            rb.linearVelocity = launchVelocity;

            // 발사 피드백을 위한 카메라 흔들림 효과
            shakingIntensity = tensionAccumulator / maxTensionAccumulator;

            // 장력 리셋
            tensionAccumulator = 0;
            monster.SetCurrentState(MonsterCatchState.Pulling);
            DelayUtils.DelaySeconds(0.5f, () => monster.SetCurrentState(MonsterCatchState.None)).Forget();
        }

        // 발사 후 궤적 라인 숨기기
        HideTrajectoryLine();

        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch/SFX_PC_Catch_SmashStart", AudioType.SFX, transform.position);
    }

    public void Initialize(CatchableMonster monster, Rigidbody rigidbody, MonsterWallDetector detector)
    {
        rb = rigidbody;
        wallDetector = detector;
        this.monster = monster;
        monsterCollider = GetComponent<Collider>();
        movementTracker = GetComponent<MovementTracker>();
        if (movementTracker == null) movementTracker = gameObject.AddComponent<MovementTracker>();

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
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.linearDamping = 2.0f;
        rb.mass = 0.8f;


        if (monsterCollider != null && monsterCollider.material == null)
        {
            var noBounceMaterial = new PhysicsMaterial("NoBounceMaterial");
            noBounceMaterial.bounciness = 0f;
            noBounceMaterial.dynamicFriction = 0.1f;
            noBounceMaterial.staticFriction = 0.1f;
            noBounceMaterial.frictionCombine = PhysicsMaterialCombine.Minimum;
            noBounceMaterial.bounceCombine = PhysicsMaterialCombine.Minimum;
            monsterCollider.material = noBounceMaterial;
        }
    }

    private void ResetState()
    {
        monster.SetCurrentState(MonsterCatchState.None);
        previousMousePosition = Vector3.zero;
        lastCollisionTime = -param.CollisionCooldown;
        shakingIntensity = 0f;
        isSlowMotion = false;
        tensionAccumulator = 0f;
        wasMonsterCaught = false;
        HideTrajectoryLine();
    }

    public void MoveTowards(Vector3 targetPosition, float speed)
    {
        if (!monster.IsCaught() || !player) return;


        var currentPosition = transform.position;
        var moveDirection = targetPosition - currentPosition;
        var distance = moveDirection.magnitude;

        // 슬로우 모션 중일 때는 앵커 포인트 업데이트
        if (isSlowMotion) springAnchorPoint = targetPosition;

        if (distance < param.MinDistanceThreshold && !isSlowMotion)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        movementDirection = moveDirection;
        //CheckForCollisions();
        if (!TryDetectMovementType(targetPosition, movementDirection))
            return;

        var state = monster.GetCurrentState();
        if (state == MonsterCatchState.Dragging)
            HandleDraggingVelocity(targetPosition, speed);
        else if (state == MonsterCatchState.Shaking)
            HandleNormalMovementVelocity(targetPosition, speed);
        else
            DevLog.LogError("Unhandled state: " + state);
        if (wallDetector.IsAgainstWall()) HandleWallCollision();

        LimitVelocity(speed);
        transform.position = new Vector3(transform.position.x, transform.position.y,
            Mathf.Lerp(transform.position.z, player.transform.position.z,
                Time.deltaTime * 10));
        previousMousePosition = targetPosition;
    }

    private void HandleDraggingVelocity(Vector3 targetPosition, float speed)


    {
        var dragFactor = param.DragDamping;

        if (isSlowMotion)
        {
            // 슬로우 모션 상态에서의 드래깅은 장력 축적에 영향을 줌
            var mouseDelta = targetPosition - previousMousePosition;
            if (mouseDelta.magnitude > 0.01f)
            {
                // 벽에 대고 끌고 있을 때 장력 축적
                tensionAccumulator += Time.deltaTime * 0.15f;
                tensionAccumulator = Mathf.Min(tensionAccumulator, maxTensionAccumulator);

                // 몬스터는 거의 움직이지 않게 (3% 속도)
                var targetSpeed = speed * slowMotionFactor * dragFactor;
                var targetVelocity = movementDirection * targetSpeed;
                rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVelocity,
                    param.Acceleration * Time.deltaTime * 0.2f);
            }
        }
        else
        {
            // 일반 상태에서는 기존 드래깅 로직 유지
            var targetSpeed = speed * 0.8f * dragFactor;
            var targetVelocity = movementDirection * targetSpeed;
            rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVelocity, param.Acceleration * Time.deltaTime);
        }
    }

    private void HandleNormalMovementVelocity(Vector3 targetPosition, float speed)
    {
        // 슬로우 모션 상태일 때는 장력 축적 우선
        if (isSlowMotion)
        {
            var mouseDelta = targetPosition - previousMousePosition;
            if (mouseDelta.magnitude > 0.01f)
            {
                // 마우스와 몬스터 사이 거리에 비례해 장력 축적
                var pullDistance = Vector3.Distance(transform.position, springAnchorPoint);
                tensionAccumulator += pullDistance * Time.deltaTime * 0.2f;
                tensionAccumulator = Mathf.Min(tensionAccumulator, maxTensionAccumulator);
            }

            // 몬스터는 거의 움직이지 않게 (3% 속도)
            rb.linearVelocity *= slowMotionFactor;
            return;
        }

        // 일반 상태에서는 기존 로직 유지
        var targetDistance = Vector3.Distance(targetPosition, transform.position);

        // 거리에 따른 속도 곡선 개선 (멱함수 사용으로 더 자연스러운 감속)
        var speedMultiplier = Mathf.Clamp(Mathf.Pow(targetDistance, 0.7f), 0.1f, 1.5f);

        // 마우스 움직임 속도 감지
        var normalMouseDelta = targetPosition - previousMousePosition;
        var mouseSpeed = normalMouseDelta.magnitude / Time.deltaTime;
        var isMouseMovingFast = mouseSpeed > 2.0f;

        // 마우스 움직임이 빠르면 더 적극적으로 따라가고, 느리면 정확하게 도달
        var adaptiveSmoothingBase = isMouseMovingFast ? 0.5f : 0.3f;
        var smoothingFactor = Mathf.Lerp(adaptiveSmoothingBase, 0.8f, Mathf.Clamp01(1.0f - targetDistance / 1.5f));

        // 방향 전환 가속도 개선
        var angleFactor = 1.0f;
        if (rb.linearVelocity.magnitude > 0.1f)
        {
            var angle = Vector3.Angle(rb.linearVelocity, movementDirection);
            angleFactor = Mathf.Lerp(1.0f, 2.5f, angle / 180.0f);
        }

        // 거리 기반 감속과 도착 부드러움 균형
        var approachDamping = Mathf.Lerp(0.4f, 1.0f, Mathf.Clamp01(targetDistance / 1.0f));


        // 마우스가 멈춘 상황 감지
        var isMouseStopped = mouseSpeed < 0.1f;
        if (isMouseStopped && targetDistance < 0.5f)
        {
            speedMultiplier *= 0.7f; // 마우스가 정지했을 때 더 부드럽게 접근
            smoothingFactor *= 1.5f; // 더 빠르게 속도 조정
        }

        // 목표 지점을 지나친 경우 감지 및 처리
        var isOvershootingTarget = Vector3.Dot(rb.linearVelocity, movementDirection) < 0 && targetDistance < 0.8f;
        if (isOvershootingTarget)
        {
            speedMultiplier *= 0.5f;
            smoothingFactor *= 2.0f;
        }

        var targetVelocity = movementDirection * speed * speedMultiplier * approachDamping;


        // 시간에 독립적인 스무딩 적용
        var timeScaledSmoothing = Mathf.Clamp01(smoothingFactor * angleFactor * Time.deltaTime * 15.0f);
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVelocity, timeScaledSmoothing);

        // 매우 가까운 거리에서의 추가 감속
        if (targetDistance < 0.3f)
        {
            var stopFactor = Mathf.Clamp01(targetDistance / 0.3f);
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

        var mouseDelta = targetPosition - previousMousePosition;
        var distance = mouseDelta.magnitude;
        var speed = distance / Time.deltaTime;

        var adjustedSpeed = speed * (defaultSensitivity / playerSensitivity);
        var rawScore = Mathf.Clamp(10 * (adjustedSpeed / (param.MaxSpeed + Mathf.Epsilon)), 0, 10);

        var level = CalculateDamageLevel(rawScore);

        var isAgainst = wallDetector.IsAgainstWall();
        var dot = Vector3.Dot(wallDetector.GetWallNormal().normalized, moveDir.normalized);
        var isDragging = isAgainst && dot < 0;
        if (isDragging)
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
        var wallNormal = wallDetector.GetWallNormal();

        if (wallDetector.IsMovingAwayFromWall(rb.linearVelocity.normalized)) return;

        var currentVelocity = rb.linearVelocity;

        if (Vector3.Dot(currentVelocity, wallNormal) < 0)
        {
            var slidingVelocity = currentVelocity - Vector3.Dot(currentVelocity, wallNormal) * wallNormal;
            slidingVelocity *= param.WallSlideDamping;

            rb.linearVelocity = slidingVelocity;

            if (slidingVelocity.magnitude > 0.1f) wallDetector.OnWallSlide?.Invoke();
        }

        var bounceDirection = wallNormal * (param.WallAvoidanceForce * 0.5f);
        rb.linearVelocity += bounceDirection;
    }

    private void CheckForCollisions()

    {
        if (Time.time - lastCollisionTime < param.CollisionCooldown) return;

        var colliders = Physics.OverlapSphere(transform.position, monsterCollider.bounds.extents.magnitude + 0.1f);

        foreach (var collider in colliders)
        {
            if (collider.gameObject == gameObject) continue;
            if (collider.isTrigger) continue;

            if (collider.gameObject.layer == LayerMask.NameToLayer("Monster"))
            {
                var health = collider.GetComponent<MonsterHealth>();
                if (health != null)
                {
                    var direction = (collider.transform.position - transform.position).normalized;
                    var pushForce = GetPushForce(movementTracker.GetSpeed());

                    health.TakeDamage(param.CollisionDamage);

                    var targetRb = collider.GetComponent<Rigidbody>();
                    if (targetRb != null) targetRb.AddForce(direction * pushForce, ForceMode.Impulse);

                    lastCollisionTime = Time.time;
                }
            }
        }
    }

    private float GetPushForce(float speed)
    {
        var rawScore = Mathf.Clamp(10 * (speed / param.MaxSpeed), 0, 10);
        var level = CalculateDamageLevel(rawScore);

        switch (level)
        {
            case DamageLevel.Strong: return param.StrongPushForce;
            case DamageLevel.Normal: return param.NormalPushForce;
            default: return param.WeakPushForce;
        }
    }


    private void LimitVelocity(float speed)
    {
        // 슬로우 모션 상태에서는 낮은 속도 제한 적용
        var speedLimit = isSlowMotion ? speed * slowMotionFactor : speed;

        if (rb.linearVelocity.magnitude > speedLimit)
            rb.linearVelocity = rb.linearVelocity.normalized * speedLimit;
    }

    public void SetSensitivity(float defaultSens, float playerSens)
    {
        defaultSensitivity = defaultSens;
        playerSensitivity = playerSens;
    }

    /// <summary>
    ///     궤적 표시 설정을 변경합니다
    /// </summary>
    public void SetTrajectorySettings(int points, float timeStep, LayerMask groundMask)
    {
        trajectoryPoints = points;
        trajectoryTimeStep = timeStep;
        groundLayerMask = groundMask;
    }

    private enum DamageLevel
    {
        Weak,
        Normal,
        Strong
    }
}