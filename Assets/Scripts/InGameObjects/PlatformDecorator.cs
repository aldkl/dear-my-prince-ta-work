using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class PlatformDecorator : MonoBehaviour
{
    public enum EdgeSpawnMode
    {
        Both,
        LeftOnly,
        RightOnly,
        None
    }

    [Header("Refs")]
    [SerializeField] private BoxCollider targetCollider;
    [SerializeField] private PlatformPropSet propSet;

    [Header("Decoration Mode")]
    [SerializeField] private bool decorateThisPlatform = true;

    // 수동으로 양쪽 캡을 어떻게 둘지 고르는 드롭다운
    [SerializeField] private EdgeSpawnMode edgeMode = EdgeSpawnMode.Both;

    // 자동 판별을 시도해서 edgeMode를 덮어쓸지 여부
    [SerializeField] private bool autoDetectEdges = false;

    [Header("Layout Per Platform")]
    [Tooltip("왼쪽 끝에서 얼마나 띄우고 시작할지")]
    [SerializeField] private float startOffsetX = 0f;

    [Tooltip("타일 간격(=폭). 비워두면 propSet.defaultSpacingX 사용")]
    [SerializeField] private float spacingX = -1f;

    [Tooltip("이 길이만큼만 장식. -1이면 콜라이더 전체 길이")]
    [SerializeField] private float maxLengthX = -1f;

    [Tooltip("월드 위로 얼마나 띄울지. 비워두면 propSet.defaultYOffset 사용")]
    [SerializeField] private float yOffsetOverride = float.NaN;

    [Tooltip("월드 Z로 얼마나 앞/뒤로 뺄지. 비워두면 propSet.defaultZOffset 사용")]
    [SerializeField] private float zOffsetOverride = float.NaN;

    [Header("Behavior")]
    [SerializeField] private bool autoUpdate = true;
    [SerializeField] private string generatedRootName = "__DECOR_GENERATED__";

    // Random
    [SerializeField] private int randomSeed = 0;
    [SerializeField] private bool lockRandomSeed = false;

    // internal
    [SerializeField, HideInInspector] private Transform generatedRoot;

    private void Reset()
    {
        if (!targetCollider) targetCollider = GetComponent<BoxCollider>();
    }

    private void OnValidate()
    {
        if (!targetCollider) targetCollider = GetComponent<BoxCollider>();

        if (!Application.isPlaying && autoUpdate)
        {
            Regenerate();
        }
    }

    public void Regenerate()
    {
        if (!decorateThisPlatform)
        {
            ClearGenerated();
            return;
        }

        if (!propSet) return;
        if (!targetCollider) return;

        float useSpacingX = (spacingX > 0f) ? spacingX : propSet.defaultSpacingX;
        if (useSpacingX <= 0f) return;

        Bounds b = targetCollider.bounds;

        // 실제로 얼마나 깔 건가?
        float usableLen = (maxLengthX < 0f) ? b.size.x : Mathf.Min(maxLengthX, b.size.x);
        if (usableLen <= 0f)
        {
            ClearGenerated();
            return;
        }

        int tileCount = Mathf.FloorToInt(usableLen / useSpacingX);
        if (tileCount < 1)
        {
            ClearGenerated();
            return;
        }

        // edgeMode 자동 추정?
        EdgeSpawnMode finalEdgeMode = edgeMode;
        if (autoDetectEdges)
        {
            finalEdgeMode = GuessEdgeMode(b);
        }

        bool allowLeftCap  = (finalEdgeMode == EdgeSpawnMode.Both || finalEdgeMode == EdgeSpawnMode.LeftOnly);
        bool allowRightCap = (finalEdgeMode == EdgeSpawnMode.Both || finalEdgeMode == EdgeSpawnMode.RightOnly);

        EnsureGeneratedRoot();
        ClearChildren(generatedRoot);

        // 랜덤 시드 잠그기
        Random.State oldState = Random.state;
        if (lockRandomSeed)
            Random.InitState(randomSeed);

        // 오프셋들
        float yOff = float.IsNaN(yOffsetOverride) ? propSet.defaultYOffset : yOffsetOverride;
        float zOff = float.IsNaN(zOffsetOverride) ? propSet.defaultZOffset : zOffsetOverride;

        float y = b.max.y + yOff;
        float z = b.center.z + zOff;

        // 배치 시작 x
        float firstCenterX = b.min.x + startOffsetX + useSpacingX * 0.5f;

        for (int i = 0; i < tileCount; i++)
        {
            float x = firstCenterX + useSpacingX * i;
            Vector3 spawnPos = new Vector3(x, y, z);

            GameObject prefabToUse = null;

            bool isFirst = (i == 0);
            bool isLast  = (i == tileCount - 1);

            if (isFirst && allowLeftCap && propSet.leftCapPrefab)
            {
                prefabToUse = propSet.leftCapPrefab;
            }
            else if (isLast && allowRightCap && propSet.rightCapPrefab)
            {
                prefabToUse = propSet.rightCapPrefab;
            }
            else
            {
                // 가운데 랜덤
                if (propSet.middlePrefabs != null && propSet.middlePrefabs.Count > 0)
                {
                    int idx = Random.Range(0, propSet.middlePrefabs.Count);
                    prefabToUse = propSet.middlePrefabs[idx];
                }
                else
                {
                    // fallback: leftCapPrefab라도 써
                    prefabToUse = propSet.leftCapPrefab;
                }
            }

            if (!prefabToUse)
                continue;

            GameObject inst = SafeInstantiate(prefabToUse, spawnPos, generatedRoot);
            inst.name = prefabToUse.name + "_" + i;
        }

        Random.state = oldState;
    }

    public void ClearGenerated()
    {
        if (generatedRoot)
        {
            ClearChildren(generatedRoot);
        }
    }

    private void EnsureGeneratedRoot()
    {
        if (generatedRoot == null)
        {
            Transform existing = transform.Find(generatedRootName);
            if (existing != null)
            {
                generatedRoot = existing;
            }
            else
            {
                GameObject rootGO = new GameObject(generatedRootName);
                // 하이어라키에서 보이게 하기 위해 hideFlags 제거
                // rootGO.hideFlags = HideFlags.None;
                rootGO.transform.SetParent(transform, worldPositionStays: false);
                generatedRoot = rootGO.transform;
            }
        }
    }

    private void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(t.GetChild(i).gameObject);
            else
                Destroy(t.GetChild(i).gameObject);
#else
            Destroy(t.GetChild(i).gameObject);
#endif
        }
    }

    private GameObject SafeInstantiate(GameObject prefab, Vector3 pos, Transform parent)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            // 회전은 프리팹 원본 유지: PrefabUtility.InstantiatePrefab이 알아서 유지해줌.
            return go;
        }
#endif
        // 런타임일 때는 직접 회전도 넣어준다
        return Instantiate(prefab, pos, prefab.transform.rotation, parent);
    }

    // 자동 엣지 판별
    private EdgeSpawnMode GuessEdgeMode(Bounds myBounds)
    {
        bool leftOpen = true;
        bool rightOpen = true;

        const float epsXY = 0.05f;

        var all = FindObjectsOfType<PlatformDecorator>();
        foreach (var other in all)
        {
            if (other == this) continue;
            if (!other.targetCollider) continue;

            Bounds ob = other.targetCollider.bounds;

            // 같은 높이라고 가정할 수 있냐?
            bool sameTop = Mathf.Abs(ob.max.y - myBounds.max.y) < epsXY;
            if (!sameTop) continue;

            // 내 왼쪽이 막혀있나? (다른 애의 오른쪽이 내 왼쪽과 맞닿음)
            if (Mathf.Abs(ob.max.x - myBounds.min.x) < epsXY)
            {
                leftOpen = false;
            }

            // 내 오른쪽이 막혀있나? (다른 애의 왼쪽이 내 오른쪽과 맞닿음)
            if (Mathf.Abs(ob.min.x - myBounds.max.x) < epsXY)
            {
                rightOpen = false;
            }
        }

        if (leftOpen && rightOpen) return EdgeSpawnMode.Both;
        if (leftOpen && !rightOpen) return EdgeSpawnMode.LeftOnly;
        if (!leftOpen && rightOpen) return EdgeSpawnMode.RightOnly;
        return EdgeSpawnMode.None;
    }

#if UNITY_EDITOR
    [ContextMenu("Regenerate Props")]
    private void CM_Regenerate()
    {
        Regenerate();
    }

    [ContextMenu("Clear Generated Props")]
    private void CM_Clear()
    {
        ClearGenerated();
    }

    // 에디터 윈도우에서 한 번에 셋업할 수 있도록 헬퍼 조금 변경
    public void ConfigureFromWindow(
        PlatformPropSet set,
        bool _autoUpdate,
        bool _decorate,
        EdgeSpawnMode _edgeMode,
        bool _autoDetectEdges,
        float _startOffsetX,
        float _spacingX,
        float _maxLengthX,
        float _yOffOverride,
        float _zOffOverride
    )
    {
        propSet = set;
        autoUpdate = _autoUpdate;
        decorateThisPlatform = _decorate;

        edgeMode = _edgeMode;
        autoDetectEdges = _autoDetectEdges;

        startOffsetX = _startOffsetX;
        spacingX = _spacingX;
        maxLengthX = _maxLengthX;

        yOffsetOverride = _yOffOverride;
        zOffsetOverride = _zOffOverride;

        Regenerate();
    }
#endif
}
