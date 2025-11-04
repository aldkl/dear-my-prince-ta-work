using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    [AddComponentMenu("Cinemachine/Procedural/Extensions/Cinemachine Confiner 3D (Multi)")]
    [SaveDuringPlay]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class CinemachineConfiner3DMulti : CinemachineExtension
    {
        const float Epsilon = 0.0001f;

        [Tooltip("카메라를 가둘 콜라이더들(직접 지정 가능)")]
        public List<Collider> BoundingVolumes = new List<Collider>();

        [Tooltip("여기서 지정한 루트의 자식 Collider들을 버튼으로 한 번에 가져옵니다.")]
        public Transform CollidersRoot;

        [ContextMenu("Refresh Colliders From Root")]
        public void RefreshCollidersFromRoot()
        {
            if (CollidersRoot == null) return;
            var childCols = CollidersRoot.GetComponentsInChildren<Collider>(includeInactive: false);
            BoundingVolumes.Clear();
            BoundingVolumes.AddRange(childCols);
        }

        [Tooltip("경계 근처에서 감속하는 거리")]
        public float SlowingDistance = 0;

        class VcamExtraState : VcamExtraStateBase
        {
            public Vector3 PreviousDisplacement;
            public Vector3 PreviousCameraPosition;
        }

        void OnValidate()
        {
            SlowingDistance = Mathf.Max(0, SlowingDistance);
        }

        public override float GetMaxDampTime() => SlowingDistance * 0.2f;

        bool IsValid
        {
            get
            {
                for (int i = 0; i < BoundingVolumes.Count; i++)
                {
                    var c = BoundingVolumes[i];
                    if (c != null && c.enabled && c.gameObject.activeInHierarchy)
                        return true;
                }
                return false;
            }
        }

        public bool CameraWasDisplaced(CinemachineVirtualCameraBase vcam)
            => GetCameraDisplacementDistance(vcam) > 0;

        public float GetCameraDisplacementDistance(CinemachineVirtualCameraBase vcam)
            => GetExtraState<VcamExtraState>(vcam).PreviousDisplacement.magnitude;

        public override void OnTargetObjectWarped(CinemachineVirtualCameraBase vcam, Transform target, Vector3 positionDelta)
        {
            var extra = GetExtraState<VcamExtraState>(vcam);
            if (extra.Vcam.Follow == target)
                extra.PreviousCameraPosition += positionDelta;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !IsValid)
                return;

            var extra = GetExtraState<VcamExtraState>(vcam);
            var camPos = state.GetCorrectedPosition();

            // 카메라 위치만 기준으로 보정
            var newPos = ConfinePointMulti(camPos);

            if (SlowingDistance > 0 && deltaTime >= 0 && vcam.PreviousStateIsValid)
            {
                var prevPos = extra.PreviousCameraPosition;
                var dir = newPos - prevPos;
                var speed = dir.magnitude;
                if (speed > Epsilon)
                {
                    var t = GetDistanceFromEdgeMulti(prevPos, dir / speed, SlowingDistance) / SlowingDistance;
                    newPos = Vector3.Lerp(prevPos, newPos, t * t * t + 0.05f);
                }
            }

            var displacement = newPos - camPos;
            state.PositionCorrection += displacement;
            extra.PreviousCameraPosition = state.GetCorrectedPosition();
            extra.PreviousDisplacement = displacement;
        }

        Vector3 ConfinePointMulti(Vector3 p)
        {
            Vector3 closestPoint = p;
            float closestDistSq = float.PositiveInfinity;

            for (int i = 0; i < BoundingVolumes.Count; i++)
            {
                var col = BoundingVolumes[i];
                if (!IsColliderUsable(col)) continue;

                var cp = col.ClosestPoint(p);
                float dSq = (cp - p).sqrMagnitude;

                // 안에 있으면 바로 반환
                if (dSq < Epsilon)
                    return p;

                if (dSq < closestDistSq)
                {
                    closestDistSq = dSq;
                    closestPoint = cp;
                }
            }

            // 전부 밖이면 가장 가까운 면으로 스냅
            return closestPoint;
        }

        float GetDistanceFromEdgeMulti(Vector3 p, Vector3 dirUnit, float max)
        {
            var testPoint = p + dirUnit * max;
            var confined = ConfinePointMulti(testPoint);
            return max - (confined - testPoint).magnitude;
        }

        static bool IsColliderUsable(Collider col)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                return false;
            if (col is MeshCollider mc && !mc.convex)
                return false; // 원본 Confiner3D 정책 유지
            return true;
        }
    }
}
