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

    public enum RowMode
    {
        SingleFront,
        SingleBack,
        DoubleFrontAndBack
    }

    [Header("Refs")]
    [SerializeField] private BoxCollider targetCollider;
    [SerializeField] private PlatformPropSet propSet;

    [Header("Core Toggles")]
    [SerializeField] private bool decorateThisPlatform = true;
    [SerializeField] private bool autoUpdate = true;

    [Header("Row Layout")]
    [SerializeField] private RowMode rowMode = RowMode.DoubleFrontAndBack;

    [Tooltip("중앙 Z 라인에서 앞/뒤 줄이 얼마나 벌어질지.\nfrontZ = centerZ - rowGapZ,\nbackZ  = centerZ + rowGapZ")]
    [SerializeField] private float rowGapZ = 0.5f;

    [Header("Length / Horizontal Layout")]
    [Tooltip("왼쪽에서 얼마나 띄우고 시작할지 (첫 타일 시작 오프셋)")]
    [SerializeField] private float startOffsetX = 0f;

    [Tooltip("원하는 기본 간격(폭). 실제 배치 시 끝까지 맞추기 위해 약간 보정됨")]
    [SerializeField] private float spacingX = 1f;

    [Tooltip("-1이면 콜라이더 폭 사용. 그 외에는 이 값만큼의 길이를 강제로 사용")]
    [SerializeField] private float maxLengthX = -1f;

    [Tooltip("행 전체 길이를 좌/우로 이만큼씩 더 늘리거나 줄임")]
    [SerializeField] private float edgePadX = 0f;

    [Tooltip("verticalSeamPrefab(세로 이음새 \"|\")만 따로 좌/우로 더 벌리거나 줄임.\n+면 seam이 더 밖으로 나간다")]
    [SerializeField] private float seamPadX = 0f;

    [Header("Vertical / Depth Offsets")]
    [Tooltip("장식이 콜라이더 위로 얼마나 뜰지. NaN이면 propSet.defaultYOffset 사용")]
    [SerializeField] private float yOffsetOverride = float.NaN;

    [Tooltip("장식의 기본 Z 오프셋. NaN이면 propSet.defaultZOffset 사용")]
    [SerializeField] private float baseZOffsetOverride = float.NaN;

    [Header("Edge Detection / Caps")]
    [Tooltip("오토로 양옆을 막을지 열지를 판단할지")]
    [SerializeField] private bool autoDetectEdges = false;

    [Tooltip("오토 꺼져있을 때 사용되는 수동 엣지 모드")]
    [SerializeField] private EdgeSpawnMode edgeMode = EdgeSpawnMode.Both;

    [Tooltip("X축 인접 판정 허용 오차")]
    [SerializeField] private float edgeXSnapTolerance = 0.06f;

    [Tooltip("이웃 상단이 이 값 이상 낮아야 열린 쪽으로 간주")]
    [SerializeField] private float edgeMinDropY = 0.15f;

    [SerializeField] private bool debugAutoEdges = false;
    [SerializeField] private bool showAutoEdgeGizmos = false;

    [Header("Generated Root")]
    [SerializeField] private string generatedRootName = "__DECOR_GENERATED__";
    [SerializeField, HideInInspector] private Transform generatedRoot;

    [Header("Random")]
    [SerializeField] private bool lockRandomSeed = false;
    [SerializeField] private int randomSeed = 0;

    private void Reset()
    {
        if (!targetCollider) targetCollider = GetComponent<BoxCollider>();
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (!targetCollider) targetCollider = GetComponent<BoxCollider>();

        if (!Application.isPlaying && autoUpdate)
        {
            EditorApplication.delayCall -= _DoDelayedRegenerate;
            EditorApplication.delayCall += _DoDelayedRegenerate;
        }
#endif
    }

#if UNITY_EDITOR
    private void _DoDelayedRegenerate()
    {
        if (this == null || !autoUpdate) return;
        Regenerate();
    }
#endif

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

        // ── 1) 가로 길이 계산 ─────────────────────────────────────────
        float colliderLeft  = b.min.x;
        float colliderRight = b.max.x;

        // "행 전체"로 쓸 좌/우 에지 (edgePadX 반영)
        float leftEdge  = colliderLeft;
        float rightEdge = colliderRight;

        float wantedLen;
        if (maxLengthX < 0f)
        {
            // 콜라이더 폭 기준 + edgePadX로 좌우 확장
            wantedLen = (colliderRight - colliderLeft) + edgePadX * 2f;
            leftEdge  = colliderLeft  - edgePadX;
            rightEdge = colliderRight + edgePadX;
        }
        else
        {
            // 강제 길이 지정: colliderLeft를 기준으로 오른쪽으로 뻗는다
            wantedLen = maxLengthX;
            rightEdge = leftEdge + wantedLen;
        }

        // ── 2) 원하는 spacing 기반으로 실제 spacing/개수 산출 ───────
        float desiredSpacing = Mathf.Max(0.0001f, spacingX);
        int   tileCount      = Mathf.Max(1, Mathf.RoundToInt(wantedLen / desiredSpacing));
        float actualSpacing  = wantedLen / tileCount;

        // 첫 타일의 중심 X:
        // leftEdge에서 startOffsetX만큼 띄우고 half-spacing만큼 들어간 지점
        float firstCenterX = leftEdge + startOffsetX + actualSpacing * 0.5f;

        // ── 3) 높이 & 기본 Z 라인 ────────────────────────────────────
        float yOff     = float.IsNaN(yOffsetOverride)     ? propSet.defaultYOffset : yOffsetOverride;
        float zBaseOff = float.IsNaN(baseZOffsetOverride) ? propSet.defaultZOffset : baseZOffsetOverride;

        float y = b.max.y + yOff;

        float centerZ = b.center.z + zBaseOff;

        // *** 여기서 Front/Back을 서로 바꿔줌 ***
        // 예전: frontZ = centerZ + rowGapZ, backZ = centerZ - rowGapZ;
        // 지금: frontZ = centerZ - rowGapZ, backZ = centerZ + rowGapZ;
        float frontZ  = centerZ - rowGapZ;
        float backZ   = centerZ + rowGapZ;

        // ── 4) 생성 루트 준비 ────────────────────────────────────────
        EnsureGeneratedRoot();
        ClearChildren(generatedRoot);

        // ── 5) 엣지 모드 결정 (오토 감지 or 수동) ─────────────────────
        EdgeSpawnMode finalEdgeMode = autoDetectEdges ? GuessEdgeMode(b) : edgeMode;

#if UNITY_EDITOR
        if (debugAutoEdges)
        {
            Debug.Log(
                $"[{name}] AutoEdges -> {finalEdgeMode} (autoDetectEdges:{autoDetectEdges})",
                this
            );
        }
#endif

        // ── 6) 랜덤 시드 고정 처리 ───────────────────────────────────
        Random.State oldState = Random.state;
        if (lockRandomSeed)
            Random.InitState(randomSeed);

        // ── 7) 세로 이음새 먼저 스폰 (seamPadX만 반영) ────────────────
        float seamLeftX  = leftEdge  - seamPadX;
        float seamRightX = rightEdge + seamPadX;
        SpawnVerticalSeams(seamLeftX, seamRightX, y, centerZ, finalEdgeMode);

        // ── 8) 앞/뒤 줄 타일+코너 스폰 ───────────────────────────────
        switch (rowMode)
        {
            case RowMode.SingleFront:
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, frontZ, finalEdgeMode, true);
                break;

            case RowMode.SingleBack:
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, backZ, finalEdgeMode, false);
                break;

            case RowMode.DoubleFrontAndBack:
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, frontZ, finalEdgeMode, true);
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, backZ,  finalEdgeMode, false);
                break;
        }

        // ── 9) 랜덤 시드 복구 ────────────────────────────────────────
        Random.state = oldState;
    }

    [ContextMenu("Clear Generated")]
    public void ClearGenerated()
    {
        if (generatedRoot)
            ClearChildren(generatedRoot);
    }

    // ───────────────────────────────────────────────────────────────
    // 스폰 유틸
    // ───────────────────────────────────────────────────────────────

    /// <summary>
    /// 양 옆에 세로 이음새(vertical seam, "|")를 중앙 Z 라인에 생성.
    /// edgeMode(열림/막힘)에 따라 해당 방향만 생성.
    /// seamPadX 적용된 seamLeftX / seamRightX 좌표를 그대로 사용.
    /// </summary>
    private void SpawnVerticalSeams(
        float seamLeftX,
        float seamRightX,
        float y,
        float centerZ,
        EdgeSpawnMode mode
    )
    {
        if (!propSet.verticalSeamPrefab) return;

        bool openLeft  = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.LeftOnly);
        bool openRight = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.RightOnly);

        if (openLeft)
            SpawnOne(propSet.verticalSeamPrefab, seamLeftX,  y, centerZ, -1);

        if (openRight)
            SpawnOne(propSet.verticalSeamPrefab, seamRightX, y, centerZ, -2);
    }

    /// <summary>
    /// 한 줄의 모든 타일을 깐다.
    /// 왼/오 끝칸은(그 방향이 열려있으면) 코너 프리팹으로 대체한다.
    /// StartOffsetX, spacing 반영된 firstCenterX 기반이라 코너도 같이 움직임.
    /// </summary>
    private void SpawnFullRow(
        float firstCenterX,
        float spacing,
        int tileCount,
        float y,
        float zRow,
        EdgeSpawnMode mode,
        bool isFrontRow
    )
    {
        bool openLeft  = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.LeftOnly);
        bool openRight = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.RightOnly);

        for (int i = 0; i < tileCount; i++)
        {
            float x = firstCenterX + spacing * i;
            bool isFirst = (i == 0);
            bool isLast  = (i == tileCount - 1);

            GameObject prefabToUse = null;

            if (isFirst && openLeft)
            {
                prefabToUse = isFrontRow
                    ? propSet.leftFrontCornerPrefab
                    : propSet.leftBackCornerPrefab;
            }
            else if (isLast && openRight)
            {
                prefabToUse = isFrontRow
                    ? propSet.rightFrontCornerPrefab
                    : propSet.rightBackCornerPrefab;
            }

            // 일반 중간 타일
            if (!prefabToUse)
            {
                prefabToUse = PickMiddlePrefab();
            }

            if (!prefabToUse) continue;

            SpawnOne(prefabToUse, x, y, zRow, i);
        }
    }

    /// <summary>
    /// 가운데(일반) 타일 프리팹을 가중치 랜덤으로 고른다.
    /// 비어있으면 null.
    /// </summary>
    private GameObject PickMiddlePrefab()
    {
        if (propSet.middlePrefabs != null && propSet.middlePrefabs.Count > 0)
        {
            int idx = WeightedPickIndex(propSet.middlePrefabs.Count, propSet.middlePrefabWeights);
            return propSet.middlePrefabs[idx];
        }
        return null;
    }

    private int WeightedPickIndex(int count, List<float> weights)
    {
        if (count <= 1) return 0;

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

            if (total <= 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    w[i] = 1f;
                }
                total = count;
            }
        }

        float r = Random.value * total;
        float acc = 0f;
        for (int i = 0; i < count; i++)
        {
            acc += w[i];
            if (r <= acc)
                return i;
        }
        return count - 1;
    }

    private void SpawnOne(GameObject prefab, float x, float y, float z, int indexForName)
    {
        Vector3 pos = new Vector3(x, y, z);
        Quaternion rot = prefab.transform.rotation;
        Vector3 desiredWorldScale = prefab.transform.localScale;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, generatedRoot);
            go.transform.SetPositionAndRotation(pos, rot);

            ApplyWorldScale(go.transform, desiredWorldScale);

            go.name = prefab.name + "_" + indexForName;
            return;
        }
#endif
        GameObject inst = Instantiate(prefab, pos, rot, generatedRoot);
        ApplyWorldScale(inst.transform, desiredWorldScale);
        inst.name = prefab.name + "_" + indexForName;
    }

    /// <summary>
    /// 부모(generatedRoot)의 스케일을 역보정해서,
    /// 자식 오브젝트의 월드 스케일이 prefab 원본 스케일이 되도록 맞춘다.
    /// (부모 스케일이 커져도 프랍 자체는 항상 1배 크기처럼 보이도록)
    /// </summary>
    private void ApplyWorldScale(Transform t, Vector3 desiredWorldScale)
    {
        if (!generatedRoot) return;

        Vector3 parentLossy = generatedRoot.lossyScale;

        float sx = parentLossy.x == 0f ? 1f : desiredWorldScale.x / parentLossy.x;
        float sy = parentLossy.y == 0f ? 1f : desiredWorldScale.y / parentLossy.y;
        float sz = parentLossy.z == 0f ? 1f : desiredWorldScale.z / parentLossy.z;

        t.localScale = new Vector3(sx, sy, sz);
    }

    private void EnsureGeneratedRoot()
    {
        if (generatedRoot != null) return;

        Transform found = transform.Find(generatedRootName);
        if (found != null)
        {
            generatedRoot = found;
        }
        else
        {
            GameObject rootGO = new GameObject(generatedRootName);
            rootGO.transform.SetParent(transform, false);
            generatedRoot = rootGO.transform;
        }
    }

    private void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            Transform child = t.GetChild(i);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Undo.DestroyObjectImmediate(child.gameObject);
            }
            else
            {
                Destroy(child.gameObject);
            }
#else
            Destroy(child.gameObject);
#endif
        }
    }

    // ───────────────────────────────────────────────────────────────
    // Auto edge detection
    // ───────────────────────────────────────────────────────────────
    /// <summary>
    /// 이웃 플랫폼과의 상대 높이에 따라
    /// 왼쪽/오른쪽이 막혔는지(캡 필요 없음) 열려있는지(캡/코너 필요)를 판단한다.
    /// - 내 왼쪽에 다른 플랫폼의 오른쪽이 거의 붙어있고,
    ///   그 플랫폼이 나보다 충분히 낮지 않으면 -> Left는 BLOCK
    /// - 비슷한 방식으로 Right도 체크
    /// </summary>
    private EdgeSpawnMode GuessEdgeMode(Bounds myBounds)
    {
        bool leftBlocked  = false;
        bool rightBlocked = false;

        float xTol    = Mathf.Max(0.0001f, edgeXSnapTolerance);
        float minDrop = Mathf.Max(0f, edgeMinDropY);

        float myLeft  = myBounds.min.x;
        float myRight = myBounds.max.x;
        float myTopY  = myBounds.max.y;

        PlatformDecorator[] all = FindObjectsOfType<PlatformDecorator>();
        foreach (PlatformDecorator other in all)
        {
            if (!other || other == this) continue;
            if (!other.targetCollider) continue;

            Bounds ob = other.targetCollider.bounds;

            float oLeft  = ob.min.x;
            float oRight = ob.max.x;
            float oTopY  = ob.max.y;

            // 왼쪽 인접? (상대의 오른쪽과 내 왼쪽이 거의 같음)
            if (Mathf.Abs(oRight - myLeft) <= xTol)
            {
                float dy = myTopY - oTopY; // 양수면 내가 더 높음(상대가 낮음)
                if (dy < minDrop)
                    leftBlocked = true;   // 충분히 낮지 않으면 막힘
            }

            // 오른쪽 인접? (상대의 왼쪽과 내 오른쪽이 거의 같음)
            if (Mathf.Abs(oLeft - myRight) <= xTol)
            {
                float dy = myTopY - oTopY;
                if (dy < minDrop)
                    rightBlocked = true;
            }

            if (leftBlocked && rightBlocked)
                break;
        }

#if UNITY_EDITOR
        if (debugAutoEdges)
        {
            Debug.Log(
                $"[{name}] Probe Left:{(leftBlocked ? "BLOCK" : "OPEN")} " +
                $"Right:{(rightBlocked ? "BLOCK" : "OPEN")} " +
                $"minDrop:{minDrop} xTol:{xTol}",
                this
            );
        }
#endif

        if (!leftBlocked && !rightBlocked) return EdgeSpawnMode.Both;
        if (!leftBlocked &&  rightBlocked) return EdgeSpawnMode.LeftOnly;
        if ( leftBlocked && !rightBlocked) return EdgeSpawnMode.RightOnly;
        return EdgeSpawnMode.None;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!showAutoEdgeGizmos || !targetCollider) return;

        Bounds b = targetCollider.bounds;
        float yTop = b.max.y;

        Gizmos.color = Color.cyan;
        // 왼/오 경계선
        Gizmos.DrawLine(
            new Vector3(b.min.x, yTop - 0.5f, b.center.z),
            new Vector3(b.min.x, yTop + 0.5f, b.center.z)
        );
        Gizmos.DrawLine(
            new Vector3(b.max.x, yTop - 0.5f, b.center.z),
            new Vector3(b.max.x, yTop + 0.5f, b.center.z)
        );

        // edgeMinDropY 기준선
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        float threshY = yTop - Mathf.Max(0f, edgeMinDropY);
        Gizmos.DrawLine(
            new Vector3(b.min.x, threshY, b.center.z),
            new Vector3(b.max.x, threshY, b.center.z)
        );
    }
#endif

    // ───────────────────────────────────────────────────────────────
    // Editor window hook
    // ───────────────────────────────────────────────────────────────
#if UNITY_EDITOR
    public void ConfigureFromWindow(
        PlatformPropSet _set,
        bool _autoUpdate,
        bool _decorateThisPlatform,
        EdgeSpawnMode _edgeMode,
        bool _autoDetectEdges,
        RowMode _rowMode,
        float _startOffsetX,
        float _spacingX,
        float _maxLengthX,
        float _edgePadX,
        float _seamPadX,
        float _yOffsetOverride,
        float _baseZOffsetOverride,
        float _rowGapZ,
        float _edgeXSnapTolerance,
        float _edgeMinDropY,
        bool _debugAutoEdges,
        bool _showAutoEdgeGizmos,
        bool _lockRandomSeed,
        int _randomSeed
    )
    {
        propSet              = _set;

        autoUpdate           = _autoUpdate;
        decorateThisPlatform = _decorateThisPlatform;

        edgeMode             = _edgeMode;
        autoDetectEdges      = _autoDetectEdges;

        rowMode              = _rowMode;

        startOffsetX         = _startOffsetX;
        spacingX             = _spacingX;
        maxLengthX           = _maxLengthX;

        edgePadX             = _edgePadX;
        seamPadX             = _seamPadX;

        yOffsetOverride      = _yOffsetOverride;
        baseZOffsetOverride  = _baseZOffsetOverride;
        rowGapZ              = _rowGapZ;

        edgeXSnapTolerance   = _edgeXSnapTolerance;
        edgeMinDropY         = _edgeMinDropY;
        debugAutoEdges       = _debugAutoEdges;
        showAutoEdgeGizmos   = _showAutoEdgeGizmos;

        lockRandomSeed       = _lockRandomSeed;
        randomSeed           = _randomSeed;

        // collider 자동 캐시
        if (!targetCollider)
            targetCollider = GetComponent<BoxCollider>();

        Regenerate();
        EditorUtility.SetDirty(this);
    }
#endif
}
