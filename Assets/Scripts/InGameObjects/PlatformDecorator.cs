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
        Both,       // [====]  왼/오 캡 모두
        LeftOnly,   // [====   왼캡만
        RightOnly,  // ====]   오른캡만
        None        // ====    캡 없이 중간만
    }

    public enum RowMode
    {
        SingleFront,        // 앞줄만
        SingleBack,         // 뒷줄만
        DoubleFrontAndBack  // 앞줄 + 뒷줄
    }

    [Header("Refs")]
    [SerializeField] private BoxCollider targetCollider;
    [SerializeField] private PlatformPropSet propSet;

    [Header("Use / Auto")]
    [SerializeField] private bool decorateThisPlatform = true;
    [SerializeField] private bool autoUpdate = true;

    [Tooltip("캡을 어디에 둘지 / 중간을 어떻게 깔지")]
    [SerializeField] private EdgeSpawnMode edgeMode = EdgeSpawnMode.Both;

    [Tooltip("양옆 플랫폼을 보고 자동으로 EdgeMode 추정해서 위 설정을 덮어쓸지")]
    [SerializeField] private bool autoDetectEdges = false;

    [Tooltip("앞줄만 / 뒷줄만 / 둘 다 깔지")]
    [SerializeField] private RowMode rowMode = RowMode.DoubleFrontAndBack;

    [Header("Horizontal Layout")]
    [Tooltip("왼쪽에서 얼마나 띄우고 시작할지")]
    [SerializeField] private float startOffsetX = 0f;

    [Tooltip("원하는 간격(폭). 실제로는 끝까지 맞추기 위해 약간 보정됨")]
    [SerializeField] private float spacingX = 1f;

    [Tooltip("이 길이만큼 장식. -1이면 BoxCollider 폭만큼, 양수면 그 수치만큼(박스보다 길어도 됨)")]
    [SerializeField] private float maxLengthX = -1f;

    [Header("Vertical / Depth Offsets")]
    [Tooltip("기준 Y 오프셋. NaN이면 propSet.defaultYOffset 사용")]
    [SerializeField] private float yOffsetOverride = float.NaN;

    [Tooltip("기준 Z 오프셋. NaN이면 propSet.defaultZOffset 사용")]
    [SerializeField] private float baseZOffsetOverride = float.NaN;

    [Tooltip(
        "중앙 Z라인(centerZ)에서 얼마나 앞/뒤로 벌릴지. " +
        "앞줄은 centerZ + rowGapZ, 뒷줄은 centerZ - rowGapZ 로 배치된다. " +
        "왼/오른쪽 캡은 항상 centerZ(갭 0)에 한 번만 생성된다."
    )]
    [SerializeField] private float rowGapZ = 0.5f;

    [Header("Generated Root")]
    [SerializeField] private string generatedRootName = "__DECOR_GENERATED__";
    [SerializeField, HideInInspector] private Transform generatedRoot;

    [Header("Random")]
    [SerializeField] private int randomSeed = 0;
    [SerializeField] private bool lockRandomSeed = false;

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

    [ContextMenu("Regenerate Props")]
    public void Regenerate()
    {
        if (!decorateThisPlatform)
        {
            ClearGenerated();
            return;
        }

        if (!propSet) return;
        if (!targetCollider) return;

        Bounds b = targetCollider.bounds;

        // 1) 실제로 깔고 싶은 전체 길이
        float wantedLen = (maxLengthX < 0f) ? b.size.x : maxLengthX;
        if (wantedLen <= 0f)
        {
            ClearGenerated();
            return;
        }

        // 2) 원하는 간격 기반으로 개수 추정 -> 끝까지 맞추도록 spacing 보정
        float desiredSpacingX = Mathf.Max(0.0001f, spacingX);
        int tileCount = Mathf.Max(1, Mathf.RoundToInt(wantedLen / desiredSpacingX));
        float actualSpacing = wantedLen / tileCount;

        // 3) 높이 / 기본 Z 오프셋
        float yOff     = float.IsNaN(yOffsetOverride)     ? propSet.defaultYOffset : yOffsetOverride;
        float zBaseOff = float.IsNaN(baseZOffsetOverride) ? propSet.defaultZOffset : baseZOffsetOverride;

        float y = b.max.y + yOff;

        // 4) 첫 타일의 중심 X
        float firstCenterX = b.min.x + startOffsetX + actualSpacing * 0.5f;

        // 5) EdgeMode 최종 결정
        EdgeSpawnMode finalEdgeMode = autoDetectEdges
            ? GuessEdgeMode(b)
            : edgeMode;

        // 6) 생성 준비
        EnsureGeneratedRoot();
        ClearChildren(generatedRoot);

        // 랜덤 고정
        Random.State oldState = Random.state;
        if (lockRandomSeed) Random.InitState(randomSeed);

        // 7) 줄들의 Z 위치 계산
        // centerZ: 캡은 항상 여기(Zgap=0)에만 생성됨
        float centerZ = b.center.z + zBaseOff;

        // 앞줄은 centerZ + rowGapZ, 뒷줄은 centerZ - rowGapZ
        float frontZ = centerZ + rowGapZ;
        float backZ  = centerZ - rowGapZ;

        // 8) 어떤 줄을 만들지 결정
        switch (rowMode)
        {
            case RowMode.SingleFront:
                // 앞줄 한 줄만 뿌리되,
                // 양 끝 캡은 centerZ로 강제해서 "Zgap 0에 한 번만" 찍는다.
                SpawnFullRow(
                    firstCenterX,
                    actualSpacing,
                    tileCount,
                    y,
                    frontZ,
                    finalEdgeMode,
                    centerZ // 캡은 중앙 Z
                );
                break;

            case RowMode.SingleBack:
                // 뒷줄 한 줄만, 동일하게 캡은 centerZ.
                SpawnFullRow(
                    firstCenterX,
                    actualSpacing,
                    tileCount,
                    y,
                    backZ,
                    finalEdgeMode,
                    centerZ // 캡은 중앙 Z
                );
                break;

            case RowMode.DoubleFrontAndBack:
                // 앞줄: 캡 포함, 근데 캡만 centerZ
                SpawnFullRow(
                    firstCenterX,
                    actualSpacing,
                    tileCount,
                    y,
                    frontZ,
                    finalEdgeMode,
                    centerZ // 캡은 중앙 Z
                );

                // 뒷줄: 중간 프랍만 (캡 없음)
                SpawnFullRow(
                    firstCenterX,
                    actualSpacing,
                    tileCount,
                    y,
                    backZ,
                    EdgeSpawnMode.None,
                    null // 캡이 없으니 override 불필요
                );
                break;
        }

        // 랜덤 복구
        Random.state = oldState;
    }

    [ContextMenu("Clear Generated Props")]
    public void ClearGenerated()
    {
        if (generatedRoot)
        {
            ClearChildren(generatedRoot);
        }
    }

    /// <summary>
    /// 한 줄(row) 전체를 생성한다.
    /// mode 해석:
    /// Both      => [====]
    /// LeftOnly  => [==== 
    /// RightOnly => ====]
    /// None      => ====    (캡 없이 중간만)
    ///
    /// capZOverride:
    ///   - null이면 무시
    ///   - 값이 있으면, 왼/오 캡(양 끝)만 그 Z로 강제로 찍는다.
    ///     (= 어떤 모드든 캡은 항상 중앙 Zgap 0에서 한 번만 존재)
    /// </summary>
    private void SpawnFullRow(
        float firstCenterX,
        float spacing,
        int tileCount,
        float y,
        float zRow,
        EdgeSpawnMode mode,
        float? capZOverride
    )
    {
        bool useLeft  = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.LeftOnly);
        bool useRight = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.RightOnly);

        for (int i = 0; i < tileCount; i++)
        {
            float x = firstCenterX + spacing * i;
            bool isFirst = (i == 0);
            bool isLast  = (i == tileCount - 1);

            GameObject prefabToUse = null;
            bool isLeftCap  = false;
            bool isRightCap = false;

            if (isFirst && useLeft && propSet.leftCapPrefab != null)
            {
                prefabToUse = propSet.leftCapPrefab;
                isLeftCap = true;
            }
            else if (isLast && useRight && propSet.rightCapPrefab != null)
            {
                prefabToUse = propSet.rightCapPrefab;
                isRightCap = true;
            }
            else
            {
                prefabToUse = PickMiddleOrFallback();
            }

            if (prefabToUse == null) continue;

            // 캡이면 capZOverride(중앙Z)로 덮어써서 항상 Zgap 0에 스폰
            float zForThis = zRow;
            if (capZOverride.HasValue && (isLeftCap || isRightCap))
            {
                zForThis = capZOverride.Value;
            }

            SpawnOne(prefabToUse, x, y, zForThis, i);
        }
    }

    private GameObject PickMiddleOrFallback()
    {
        if (propSet.middlePrefabs != null && propSet.middlePrefabs.Count > 0)
        {
            int idx = WeightedPickIndex(
                propSet.middlePrefabs.Count,
                propSet.middlePrefabWeights
            );
            return propSet.middlePrefabs[idx];
        }
        // fallback: 없으면 leftCap이라도 써준다
        return propSet.leftCapPrefab;
    }
    
    // weights가 null/비어있거나 길이가 다르면 모두 1로 균등 취급
    private int WeightedPickIndex(int count, List<float> weights)
    {
        // 1) 안전 처리: count 검증
        if (count <= 1) return 0;

        // 2) 유효 가중치 배열 준비
        //    - 비었거나 길이 불일치면 1로 채운다
        //    - 0 이하 값들은 0으로 클램프
        float total = 0f;
        float[] w = new float[count];

        if (weights == null || weights.Count != count)
        {
            for (int i = 0; i < count; i++)
            {
                w[i] = 1f;
                total += 1f;
            }
        }
        else
        {
            for (int i = 0; i < count; i++)
            {
                float wi = weights[i];
                if (wi < 0f) wi = 0f;
                w[i] = wi;
                total += wi;
            }

            // 전부 0 이하였다면(합이 0) → 균등 랜덤 폴백
            if (total <= 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    w[i] = 1f;
                }
                total = count;
            }
        }

        // 3) 룰렛 휠 선택
        float r = Random.value * total;
        float acc = 0f;
        for (int i = 0; i < count; i++)
        {
            acc += w[i];
            if (r <= acc)
                return i;
        }
        // 부동소수 안전망
        return count - 1;
    }
    /// <summary>
    /// 프리팹을 하나 실제로 생성.
    /// 부모 스케일이 어떻게 되어 있든 간에
    /// 결과 월드 스케일을 prefab 원본처럼 유지하도록 보정한다.
    /// </summary>
    private void SpawnOne(GameObject prefab, float x, float y, float z, int indexForName)
    {
        Vector3 spawnPos = new Vector3(x, y, z);
        Quaternion rot = prefab.transform.rotation;

        // 우리가 유지하고 싶은 "최종 월드 스케일"
        // (prefab의 현재 localScale을 그대로 이상적인 월드스케일로 취급)
        Vector3 desiredWorldScale = prefab.transform.localScale;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, generatedRoot);
            go.transform.SetPositionAndRotation(spawnPos, rot);

            // 월드 스케일 보정
            ApplyWorldScale(go.transform, desiredWorldScale);

            go.name = prefab.name + "_" + indexForName;
            return;
        }
#endif
        var inst = Object.Instantiate(prefab, spawnPos, rot, generatedRoot);

        // 월드 스케일 보정
        ApplyWorldScale(inst.transform, desiredWorldScale);

        inst.name = prefab.name + "_" + indexForName;
    }

    /// <summary>
    /// 부모(generatedRoot)의 lossyScale을 역보정해서
    /// 자식의 최종 월드 스케일이 desiredWorldScale이 되도록 만든다.
    /// 즉 부모를 2배 키워도 잔디는 안 뚱뚱해진다.
    /// </summary>
    private void ApplyWorldScale(Transform t, Vector3 desiredWorldScale)
    {
        if (!generatedRoot)
            return;

        Vector3 parentLossy = generatedRoot.lossyScale;

        // 0 나누기 방지
        float sx = parentLossy.x == 0f ? 1f : desiredWorldScale.x / parentLossy.x;
        float sy = parentLossy.y == 0f ? 1f : desiredWorldScale.y / parentLossy.y;
        float sz = parentLossy.z == 0f ? 1f : desiredWorldScale.z / parentLossy.z;

        t.localScale = new Vector3(sx, sy, sz);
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
                Object.Destroy(t.GetChild(i).gameObject);
#else
            Object.Destroy(t.GetChild(i).gameObject);
#endif
        }
    }

    /// <summary>
    /// 주변 플랫폼을 보고 자동으로 EdgeMode 추정.
    /// - 내 왼쪽이 비어있고 오른쪽도 비어있으면      Both
    /// - 내 왼쪽만 비어있고 오른쪽은 붙어있으면      LeftOnly
    /// - 내 오른쪽만 비어있고 왼쪽은 붙어있으면      RightOnly
    /// - 양쪽 다 붙어있으면                         None
    /// </summary>
    private EdgeSpawnMode GuessEdgeMode(Bounds myBounds)
    {
        bool neighborLeft  = false;
        bool neighborRight = false;
        const float eps = 0.05f;

        var all = FindObjectsOfType<PlatformDecorator>();
        foreach (var other in all)
        {
            if (other == this) continue;
            if (!other || !other.targetCollider) continue;

            Bounds ob = other.targetCollider.bounds;

            bool sameTop = Mathf.Abs(ob.max.y - myBounds.max.y) < eps;
            if (!sameTop) continue;

            // 왼쪽이 막혀 있나?
            if (Mathf.Abs(ob.max.x - myBounds.min.x) < eps)
                neighborLeft = true;

            // 오른쪽이 막혀 있나?
            if (Mathf.Abs(ob.min.x - myBounds.max.x) < eps)
                neighborRight = true;
        }

        if (!neighborLeft && !neighborRight) return EdgeSpawnMode.Both;
        if (!neighborLeft && neighborRight)  return EdgeSpawnMode.LeftOnly;
        if (neighborLeft && !neighborRight)  return EdgeSpawnMode.RightOnly;
        return EdgeSpawnMode.None;
    }

#if UNITY_EDITOR
    public void ConfigureFromWindow(
        PlatformPropSet set,
        bool _autoUpdate,
        bool _decorate,
        EdgeSpawnMode _edgeMode,
        bool _autoDetectEdges,
        RowMode _rowMode,
        float _startOffsetX,
        float _spacingX,
        float _maxLengthX,
        float _yOffOverride,
        float _baseZOffOverride,
        float _rowGapZ
    )
    {
        propSet              = set;
        autoUpdate           = _autoUpdate;
        decorateThisPlatform = _decorate;

        edgeMode             = _edgeMode;
        autoDetectEdges      = _autoDetectEdges;

        rowMode              = _rowMode;

        startOffsetX         = _startOffsetX;
        spacingX             = _spacingX;
        maxLengthX           = _maxLengthX;

        yOffsetOverride      = _yOffOverride;
        baseZOffsetOverride  = _baseZOffOverride;
        rowGapZ              = _rowGapZ;

        Regenerate();
        EditorUtility.SetDirty(this);
    }
#endif
}
