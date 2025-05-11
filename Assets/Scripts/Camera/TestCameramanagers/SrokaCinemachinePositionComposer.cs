using UnityEngine;
using UnityEngine.Serialization;
using Unity.Cinemachine;

/// <summary>
/// 이것은 컴포넌트 파이프라인의 Body 섹션에 있는 Cinemachine 컴포넌트입니다.
/// 이 컴포넌트의 역할은 카메라를 오프셋과 댐핑을 적용하여 카메라의 트래킹 대상 오브젝트와
/// 고정된 스크린 공간 관계로 배치하는 것입니다.
///
/// 카메라는 먼저 카메라 Z축을 따라 이동하여 대상이 카메라의 X-Y 평면으로부터
/// 원하는 거리에 위치하도록 합니다. 그런 다음 대상이 카메라 화면의 원하는 위치에
/// 오도록 카메라의 XY 평면을 따라 이동합니다.
///
/// Position Composer는 오직 카메라의 공간 위치만 변경합니다. 카메라를
/// 재지향하거나 다른 방식으로 카메라를 조준하지 않습니다.
///
/// 이 컴포넌트가 제대로 작동하려면 카메라의 트래킹 대상이 null이 아니어야 합니다.
/// 트래킹 대상은 카메라가 무엇을 보고 있는지 정의합니다.
/// </summary>
[AddComponentMenu("Cinemachine/Procedural/Position Control/Sroka Cinemachine Position Composer")]
[SaveDuringPlay]
[DisallowMultipleComponent]
[CameraPipeline(CinemachineCore.Stage.Body)]
[RequiredTarget(RequiredTargetAttribute.RequiredTargets.Tracking)]
public class SrokaPositionComposer : CinemachineComponentBase
    , CinemachineFreeLookModifier.IModifiablePositionDamping
    , CinemachineFreeLookModifier.IModifiableDistance
    , CinemachineFreeLookModifier.IModifiableComposition
{
    /// <summary>대상으로부터 유지할 카메라 축을 따라의 거리</summary>
    [Header("Camera Position")] [Tooltip("대상으로부터 유지할 카메라 축을 따라의 거리")]
    public float CameraDistance = 10f;

    /// <summary>대상이 지정된 카메라 거리에서 이 거리 내에 있으면
    /// 카메라는 z축을 따라 이동하지 않습니다</summary>
    [Tooltip("대상이 지정된 카메라 거리에서 이 거리 내에 있으면 "
             + "카메라는 z축을 따라 이동하지 않습니다")]
    public float DeadZoneDepth = 0;

    /// <summary>스크린 공간 구성 설정</summary>
    [Header("Composition")] [HideFoldout] public ScreenComposerSettings Composition = ScreenComposerSettings.Default;

    /// <summary>이 카메라가 활성화될 때 대상을 화면 중앙에 강제 배치합니다.  
    /// false인 경우, 대상을 데드 존의 가장자리로 고정합니다</summary>
    [Tooltip("이 카메라가 활성화될 때 대상을 화면 중앙에 강제 배치합니다. false인 경우, "
             + "대상을 데드 존의 가장자리로 고정합니다")]
    public bool CenterOnActivate = true;

    /// <summary>
    /// 대상 오브젝트로부터의 오프셋(대상 로컬 좌표계 기준). 카메라는
    /// 대상의 위치에 이 오프셋을 더한 지점을 프레이밍하려고 시도합니다. 대상의 원점이
    /// 카메라가 관심을 가져야 할 지점이 아닌 경우를 수정하기 위해 사용하세요.
    /// </summary>
    [Header("Target Tracking")]
    [Tooltip("대상 오브젝트로부터의 오프셋(대상 로컬 좌표계 기준). "
             + "카메라는 대상의 위치에 이 오프셋을 더한 지점을 프레이밍하려고 시도합니다. "
             + "대상의 원점이 카메라가 관심을 가져야 할 지점이 아닌 경우를 수정하기 위해 사용하세요.")]
    [FormerlySerializedAs("TrackedObjectOffset")]
    public Vector3 TargetOffset;

    /// <summary>카메라가 스크린 공간에서 대상을 얼마나 적극적으로 따라가려 하는지를 결정합니다.
    /// 작은 값은 더 민감하게 반응하여 대상을 데드 존 안에 유지하기 위해 카메라를 빠르게 방향 전환합니다.
    /// 큰 값은 더 무겁고 천천히 반응하는 카메라 동작을 제공합니다.
    /// 수직 및 수평 설정에 다른 값을 사용하면 다양한 카메라 동작을 얻을 수 있습니다.</summary>
    [Tooltip("카메라가 스크린 공간에서 대상을 얼마나 적극적으로 따라가려 하는지를 결정합니다. "
             + "작은 값은 더 민감하게 반응하여 대상을 데드 존 안에 유지하기 위해 카메라를 빠르게 방향 전환합니다. "
             + "큰 값은 더 무겁고 천천히 반응하는 카메라 동작을 제공합니다. 수직 및 수평 설정에 다른 값을 "
             + "사용하면 다양한 카메라 동작을 얻을 수 있습니다.")]
    public Vector3 Damping;

    /// <summary>이 설정은 컴포저에게 대상의 움직임을 기반으로 대상 오프셋을 조정하도록 지시합니다.
    /// 컴포저는 대상이 미래의 어느 시점에 있을 것으로 예상되는 지점을 보게 됩니다.</summary>
    [FoldoutWithEnabledButton] public LookaheadSettings Lookahead;

    const float kMinimumCameraDistance = 0.01f;

    /// <summary>댐핑을 위한 상태 정보</summary>
    Vector3 m_PreviousCameraPosition = Vector3.zero;

    internal PositionPredictor m_Predictor = new PositionPredictor(); // 테스트용 내부 변수
    Quaternion m_prevRotation;

    bool m_InheritingPosition;

    void Reset()
    {
        TargetOffset = Vector3.zero;
        Lookahead = new LookaheadSettings();
        Damping = Vector3.one;
        CameraDistance = 10;
        Composition = ScreenComposerSettings.Default;
        DeadZoneDepth = 0;
        CenterOnActivate = true;
    }

    void OnValidate()
    {
        Damping.x = Mathf.Max(0, Damping.x);
        Damping.y = Mathf.Max(0, Damping.y);
        Damping.z = Mathf.Max(0, Damping.z);
        CameraDistance = Mathf.Max(kMinimumCameraDistance, CameraDistance);
        DeadZoneDepth = Mathf.Max(0, DeadZoneDepth);
        Composition.Validate();
    }

    ScreenComposerSettings CinemachineFreeLookModifier.IModifiableComposition.Composition
    {
        get => Composition;
        set => Composition = value;
    }

    Vector3 CinemachineFreeLookModifier.IModifiablePositionDamping.PositionDamping
    {
        get => Damping;
        set => Damping = value;
    }

    float CinemachineFreeLookModifier.IModifiableDistance.Distance
    {
        get => CameraDistance;
        set => CameraDistance = value;
    }

    /// <summary>컴포넌트가 활성화되어 있고 유효한 Follow 대상이 있으면 true</summary>
    public override bool IsValid => enabled && FollowTarget != null;

    /// <summary>이 컴포넌트가 구현하는 Cinemachine 파이프라인 단계를 가져옵니다.
    /// 항상 Body 단계를 반환합니다</summary>
    public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

    /// <summary>FramingTransposer 알고리즘은 카메라 방향을 입력으로 받기 때문에,
    /// Body 컴포넌트지만 Aim 이후에 적용되어야 합니다</summary>
    public override bool BodyAppliesAfterAim => true;

    /// <summary>인스펙터용 내부 API</summary>
    internal Vector3 TrackedPoint { get; private set; }

    /// <summary>대상이 워프되었음을 사용자에게 알리기 위해 호출됩니다.
    /// 이를 통해 카메라도 원활하게 워프되도록 내부 상태를 업데이트할 수 있습니다.</summary>
    /// <param name="target">워프된 오브젝트</param>
    /// <param name="positionDelta">대상 위치의 변화량</param>
    public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
    {
        base.OnTargetObjectWarped(target, positionDelta);
        if (target == FollowTarget)
        {
            m_PreviousCameraPosition += positionDelta;
            m_Predictor.ApplyTransformDelta(positionDelta);
        }
    }

    /// <summary>
    /// 가상 카메라가 주어진 위치와 방향을 취하도록 강제합니다
    /// </summary>
    /// <param name="pos">취할 월드 공간 위치</param>
    /// <param name="rot">취할 월드 공간 방향</param>
    public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
    {
        base.ForceCameraPosition(pos, rot);
        m_PreviousCameraPosition = pos;
        m_prevRotation = rot;
    }

    /// <summary>
    /// 이 컴포넌트에 필요한 최대 댐핑 시간을 보고합니다.
    /// </summary>
    /// <returns>이 컴포넌트의 가장 높은 댐핑 설정</returns>
    public override float GetMaxDampTime() => Mathf.Max(Damping.x, Mathf.Max(Damping.y, Damping.z));

    /// <summary>이 가상 카메라가 활성화되고 있다는 알림입니다.
    /// 기본 클래스 구현은 아무 작업도 수행하지 않습니다.</summary>
    /// <param name="fromCam">비활성화되는 카메라. null일 수 있습니다.</param>
    /// <param name="worldUp">CinemachineBrain에 의해 설정된 기본 월드 Up</param>
    /// <param name="deltaTime">시간 기반 효과를 위한 델타 시간(0 이하이면 무시)</param>
    /// <returns>이 호출의 결과로 vcam이 내부 업데이트를 수행해야 하면 true</returns>
    public override bool OnTransitionFromCamera(
        ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
    {
        if (fromCam != null
            && (VirtualCamera.State.BlendHint & CameraState.BlendHints.InheritPosition) != 0
            && !CinemachineCore.IsLiveInBlend(VirtualCamera))
        {
            m_PreviousCameraPosition = fromCam.State.RawPosition;
            m_prevRotation = fromCam.State.RawOrientation;
            m_InheritingPosition = true;
            return true;
        }

        return false;
    }

    // 스크린 좌표에서 정규화된 직교 거리 좌표로 변환
    private Rect ScreenToOrtho(Rect rScreen, float orthoSize, float aspect)
    {
        var r = new Rect();
        r.yMax = 2 * orthoSize * ((1f - rScreen.yMin) - 0.5f);
        r.yMin = 2 * orthoSize * ((1f - rScreen.yMax) - 0.5f);
        r.xMin = 2 * orthoSize * aspect * (rScreen.xMin - 0.5f);
        r.xMax = 2 * orthoSize * aspect * (rScreen.xMax - 0.5f);
        return r;
    }

    private Vector3 OrthoOffsetToScreenBounds(Vector3 targetPos2D, Rect screenRect)
    {
        // 외부에 있으면 screenRect의 가장자리로 가져옵니다. 내부에 있으면 그대로 둡니다.
        var delta = Vector3.zero;
        if (targetPos2D.x < screenRect.xMin)
            delta.x += targetPos2D.x - screenRect.xMin;
        if (targetPos2D.x > screenRect.xMax)
            delta.x += targetPos2D.x - screenRect.xMax;
        if (targetPos2D.y < screenRect.yMin)
            delta.y += targetPos2D.y - screenRect.yMin;
        if (targetPos2D.y > screenRect.yMax)
            delta.y += targetPos2D.y - screenRect.yMax;
        return delta;
    }

    /// <summary>트랜스포저 규칙에 따라 가상 카메라를 배치합니다.</summary>
    /// <param name="curState">현재 카메라 상태</param>
    /// <param name="deltaTime">댐핑에 사용됩니다. 0 미만이면 댐핑이 수행되지 않습니다.</param>
    public override void MutateCameraState(ref CameraState curState, float deltaTime)
    {
        var lens = curState.Lens;
        var followTargetPosition = FollowTargetPosition + (FollowTargetRotation * TargetOffset);
        bool previousStateIsValid = deltaTime >= 0 && VirtualCamera.PreviousStateIsValid;
        if (!previousStateIsValid || VirtualCamera.FollowTargetChanged)
            m_Predictor.Reset();
        if (!previousStateIsValid)
        {
            m_PreviousCameraPosition = curState.RawPosition;
            m_prevRotation = curState.RawOrientation;
            if (!m_InheritingPosition && CenterOnActivate)
            {
                m_PreviousCameraPosition = FollowTargetPosition
                                           + (curState.RawOrientation * Vector3.back) * CameraDistance;
            }
        }

        if (!IsValid)
        {
            m_InheritingPosition = false;
            return;
        }

        var verticalFOV = lens.FieldOfView;

        TrackedPoint = followTargetPosition;
        if (Lookahead.Enabled && Lookahead.Time > Epsilon)
        {
            m_Predictor.Smoothing = Lookahead.Smoothing;
            m_Predictor.AddPosition(followTargetPosition, deltaTime);
            var delta = m_Predictor.PredictPositionDelta(Lookahead.Time);
            if (Lookahead.IgnoreY)
                delta = delta.ProjectOntoPlane(curState.ReferenceUp);
            TrackedPoint = followTargetPosition + delta;
        }

        if (!curState.HasLookAt() || curState.ReferenceLookAt == FollowTargetPosition)
            curState.ReferenceLookAt = followTargetPosition;

        // 비댐핑 카메라 방향 변경 허용
        Quaternion localToWorld = curState.RawOrientation;
        if (previousStateIsValid)
        {
            var q = localToWorld * Quaternion.Inverse(m_prevRotation);
            m_PreviousCameraPosition = TrackedPoint + q * (m_PreviousCameraPosition - TrackedPoint);
        }

        m_prevRotation = localToWorld;

        // 카메라 로컬 공간에서 작업
        var camPosWorld = m_PreviousCameraPosition;
        var worldToLocal = Quaternion.Inverse(localToWorld);
        var cameraPos = worldToLocal * camPosWorld;
        var targetPos = (worldToLocal * TrackedPoint) - cameraPos;
        var lookAtPos = targetPos;

        // 카메라 z를 따라 이동
        var cameraOffset = Vector3.zero;
        float cameraMin = Mathf.Max(kMinimumCameraDistance, CameraDistance - DeadZoneDepth / 2);
        float cameraMax = Mathf.Max(cameraMin, CameraDistance + DeadZoneDepth / 2);
        float targetZ = Mathf.Min(targetPos.z, lookAtPos.z);
        if (targetZ < cameraMin)
            cameraOffset.z = targetZ - cameraMin;
        if (targetZ > cameraMax)
            cameraOffset.z = targetZ - cameraMax;

        // XY 평면을 따라 이동
        float screenSize = lens.Orthographic
            ? lens.OrthographicSize
            : Mathf.Tan(0.5f * verticalFOV * Mathf.Deg2Rad) * (targetZ - cameraOffset.z);
        var softGuideOrtho = ScreenToOrtho(Composition.DeadZoneRect, screenSize, lens.Aspect);
        if (!previousStateIsValid)
        {
            // 댐핑이나 하드 경계가 없으면 소프트 존을 건너뛰고 중앙 경계로 스냅합니다
            var rect = softGuideOrtho;
            if (CenterOnActivate && !m_InheritingPosition)
                rect = new Rect(rect.center, Vector2.zero); // 중앙으로 강제 이동
            cameraOffset += OrthoOffsetToScreenBounds(targetPos, rect);
        }
        else
        {
            // 댐핑과 함께 소프트 존을 통해 이동
            cameraOffset += OrthoOffsetToScreenBounds(targetPos, softGuideOrtho);
            cameraOffset = VirtualCamera.DetachedFollowTargetDamp(cameraOffset, Damping, deltaTime);

            // 실제 대상(예측 위치가 아닌)이 여전히 프레임 안에 있는지 확인
            if (Composition.HardLimits.Enabled
                && (deltaTime < 0 || VirtualCamera.FollowTargetAttachment > 1 - Epsilon))
            {
                var hardGuideOrtho = ScreenToOrtho(Composition.HardLimitsRect, screenSize, lens.Aspect);
                var realTargetPos = (worldToLocal * followTargetPosition) - cameraPos;
                cameraOffset += OrthoOffsetToScreenBounds(
                    realTargetPos - cameraOffset, hardGuideOrtho);
            }
        }

        curState.RawPosition = camPosWorld + localToWorld * cameraOffset;
        m_PreviousCameraPosition = curState.RawPosition;

        m_InheritingPosition = false;
    }
}