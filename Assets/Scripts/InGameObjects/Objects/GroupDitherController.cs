using System.Collections.Generic;
using UnityEngine;

public class GroupDitherController : MonoBehaviour
{
    [Tooltip("디더링 그룹에 포함될 렌더러들")]
    public List<Renderer> renderers = new List<Renderer>();

    [Tooltip("거리 계산 기준점 (보통 그룹 루트 오브젝트)")]
    public Transform referencePoint;

    [Tooltip("카메라와 기준점 사이 거리가 이 값 이하면 디더링 활성")]
    public float customDistance = 5f;

    [Header("디더링 거리 범위")]
    public float minDist = 0f;
    public float maxDist = 10f;

    public bool enableDither = true;

    MaterialPropertyBlock mpb;

    Camera targetCamera;

    void Start()
    {
        targetCamera = Camera.main;
        if (referencePoint == null)
            referencePoint = transform;

        mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        if (renderers.Count == 0 || targetCamera == null || referencePoint == null)
            return;

        float camDist = Vector3.Distance(targetCamera.transform.position, referencePoint.position);

        Debug.Log("asdasdca2323442c" + camDist);
        if (camDist <= customDistance && enableDither)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat("_GroupMinDist", camDist);
                mpb.SetFloat("_MinDist", minDist);
                mpb.SetFloat("_MaxDist", maxDist);
                Debug.Log("asdasdcac" + camDist);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}