using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class PlatformDecorator : MonoBehaviour
{
    public enum EdgeSpawnMode { Both, LeftOnly, RightOnly, None }
    public enum RowMode { SingleFront, SingleBack, DoubleFrontAndBack }

    [Header("Refs")]
    [SerializeField] private BoxCollider targetCollider;
    [SerializeField] private PlatformPropSet propSet;

    [Header("Auto / Use")]
    [SerializeField] private bool decorateThisPlatform = true;
    [SerializeField] private bool autoUpdate = true;

    [Header("Edge Detection")]
    [SerializeField] private EdgeSpawnMode edgeMode = EdgeSpawnMode.Both;   // 수동 모드(오토 꺼졌을 때 사용)
    [SerializeField] private bool autoDetectEdges = false;
    [Tooltip("X축 인접 허용 오차")]
    [SerializeField] private float edgeXSnapTolerance = 0.06f;
    [Tooltip("이웃 상단이 이 값 이상 낮으면 열린 것으로 간주")]
    [SerializeField] private float edgeMinDropY = 0.15f;
    [SerializeField] private bool debugAutoEdges = false;
    [SerializeField] private bool showAutoEdgeGizmos = false;

    [Header("Row Layout")]
    [SerializeField] private RowMode rowMode = RowMode.DoubleFrontAndBack;
    [Tooltip("중앙Z에서의 앞/뒤 오프셋. 앞줄=centerZ+rowGapZ, 뒷줄=centerZ-rowGapZ")]
    [SerializeField] private float rowGapZ = 0.5f;

    [Header("Length / Offset")]
    [SerializeField] private float startOffsetX = 0f;
    [SerializeField] private float spacingX = 1f;
    [SerializeField] private float maxLengthX = -1f;   // -1이면 콜라이더 폭 사용
    [Tooltip("MaxLengthX=-1일 때만 유효. 좌/우 끝을 이만큼씩 연장(+)/축소(-)")]
    [SerializeField] private float edgePadX = 0f;

    [Header("Offsets (Y/Z)")]
    [Tooltip("NaN이면 propSet.defaultYOffset 사용")]
    [SerializeField] private float yOffsetOverride = float.NaN;
    [Tooltip("NaN이면 propSet.defaultZOffset 사용")]
    [SerializeField] private float baseZOffsetOverride = float.NaN;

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
        if (!decorateThisPlatform) { ClearGenerated(); return; }
        if (!propSet || !targetCollider) return;

        Bounds b = targetCollider.bounds;

        // ====== 길이/경계 계산 ======
        float leftEdge = b.min.x;
        float rightEdge = b.max.x;
        float wantedLen;

        if (maxLengthX < 0f)
        {
            wantedLen = (rightEdge - leftEdge) + edgePadX * 2f;
            leftEdge  -= edgePadX;
            rightEdge += edgePadX;
        }
        else
        {
            wantedLen = maxLengthX;
        }

        float desiredSpacing = Mathf.Max(0.001f, spacingX);
        int   tileCount      = Mathf.Max(1, Mathf.RoundToInt(wantedLen / desiredSpacing));
        float actualSpacing  = wantedLen / tileCount;

        float firstCenterX = leftEdge + startOffsetX + actualSpacing * 0.5f;

        float yOff = float.IsNaN(yOffsetOverride)     ? propSet.defaultYOffset : yOffsetOverride;
        float zOff = float.IsNaN(baseZOffsetOverride) ? propSet.defaultZOffset : baseZOffsetOverride;

        float y       = b.max.y;
        y += yOff;

        float centerZ = b.center.z + zOff;
        float frontZ  = centerZ + rowGapZ;
        float backZ   = centerZ - rowGapZ;

        EnsureGeneratedRoot();
        ClearChildren(generatedRoot);

        // ====== 엣지 모드 결정 (오토가 꺼져있으면 수동 edgeMode 사용) ======
        EdgeSpawnMode mode = autoDetectEdges ? GuessEdgeMode(b) : edgeMode;

#if UNITY_EDITOR
        if (debugAutoEdges)
            Debug.Log($"[{name}] AutoEdges → {mode} (auto:{autoDetectEdges})");
#endif

        // 랜덤 시드 고정(옵션)
        Random.State oldState = Random.state;
        if (lockRandomSeed) Random.InitState(randomSeed);

        // ====== 중앙 세로 이음새 먼저 배치 ======
        SpawnVerticalSeams(leftEdge, rightEdge, y, centerZ, mode);

        // ====== 줄 생성 (코너 L + 중간 프랍) ======
        switch (rowMode)
        {
            case RowMode.SingleFront:
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, frontZ, mode, true);
                break;
            case RowMode.SingleBack:
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, backZ,  mode, false);
                break;
            case RowMode.DoubleFrontAndBack:
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, frontZ, mode, true);
                SpawnFullRow(firstCenterX, actualSpacing, tileCount, y, backZ,  mode, false);
                break;
        }

        Random.state = oldState;
    }

    [ContextMenu("Clear Generated")]
    public void ClearGenerated()
    {
        if (generatedRoot) ClearChildren(generatedRoot);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    // 스폰 유틸
    // ─────────────────────────────────────────────────────────────────────────────

    private void SpawnVerticalSeams(float leftX, float rightX, float y, float zCenter, EdgeSpawnMode mode)
    {
        if (!propSet.verticalSeamPrefab) return;

        bool openLeft  = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.LeftOnly);
        bool openRight = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.RightOnly);

        if (openLeft)
            SpawnOne(propSet.verticalSeamPrefab, leftX,  y, zCenter, -1);
        if (openRight)
            SpawnOne(propSet.verticalSeamPrefab, rightX, y, zCenter, -2);
    }

    private void SpawnFullRow(
        float firstCenterX, float spacing, int tileCount,
        float y, float zRow, EdgeSpawnMode mode, bool isFrontRow)
    {
        bool openLeft  = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.LeftOnly);
        bool openRight = (mode == EdgeSpawnMode.Both || mode == EdgeSpawnMode.RightOnly);

        for (int i = 0; i < tileCount; i++)
        {
            float x = firstCenterX + spacing * i;
            bool isFirst = (i == 0);
            bool isLast  = (i == tileCount - 1);

            GameObject prefabToUse;

            // 끝칸: 열린 방향이면 코너(L), 아니면 중앙 프랍
            if (isFirst && openLeft)
            {
                prefabToUse = isFrontRow ? propSet.cornerFrontPrefab : propSet.cornerBackPrefab;
                if (!prefabToUse) prefabToUse = PickMiddleOrFallback();
            }
            else if (isLast && openRight)
            {
                prefabToUse = isFrontRow ? propSet.cornerFrontPrefab : propSet.cornerBackPrefab;
                if (!prefabToUse) prefabToUse = PickMiddleOrFallback();
            }
            else
            {
                prefabToUse = PickMiddleOrFallback();
            }

            if (!prefabToUse) continue;
            SpawnOne(prefabToUse, x, y, zRow, i);
        }
    }

    private GameObject PickMiddleOrFallback()
    {
        if (propSet.middlePrefabs != null && propSet.middlePrefabs.Count > 0)
        {
            int idx = WeightedPickIndex(propSet.middlePrefabs.Count, propSet.middlePrefabWeights);
            return propSet.middlePrefabs[idx];
        }
        // 안전 폴백
        if (propSet.leftCapPrefab) return propSet.leftCapPrefab;
        if (propSet.rightCapPrefab) return propSet.rightCapPrefab;
        return null;
    }

    private int WeightedPickIndex(int count, List<float> weights)
    {
        if (count <= 1) return 0;

        float total = 0f;
        float[] w = new float[count];

        if (weights == null || weights.Count != count)
        {
            for (int i = 0; i < count; i++) { w[i] = 1f; total += 1f; }
        }
        else
        {
            for (int i = 0; i < count; i++) { w[i] = Mathf.Max(0f, weights[i]); total += w[i]; }
            if (total <= 0f) { for (int i = 0; i < count; i++) w[i] = 1f; total = count; }
        }

        float r = Random.value * total;
        float acc = 0f;
        for (int i = 0; i < count; i++)
        {
            acc += w[i];
            if (r <= acc) return i;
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
        var inst = Instantiate(prefab, pos, rot, generatedRoot);
        ApplyWorldScale(inst.transform, desiredWorldScale);
        inst.name = prefab.name + "_" + indexForName;
    }

    private void ApplyWorldScale(Transform t, Vector3 worldScale)
    {
        if (!generatedRoot) return;
        Vector3 parent = generatedRoot.lossyScale;
        t.localScale = new Vector3(
            parent.x == 0 ? 1 : worldScale.x / parent.x,
            parent.y == 0 ? 1 : worldScale.y / parent.y,
            parent.z == 0 ? 1 : worldScale.z / parent.z
        );
    }

    private void EnsureGeneratedRoot()
    {
        if (generatedRoot) return;
        Transform found = transform.Find(generatedRootName);
        if (found) generatedRoot = found;
        else
        {
            GameObject go = new GameObject(generatedRootName);
            go.transform.SetParent(transform, false);
            generatedRoot = go.transform;
        }
    }

    private void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var g = t.GetChild(i).gameObject;
#if UNITY_EDITOR
            if (!Application.isPlaying) Undo.DestroyObjectImmediate(g);
            else Destroy(g);
#else
            Destroy(g);
#endif
        }
    }

    // ─────────────────────────────────────────────────────────────────────────────
    // Auto Edge 판정: 옆이 충분히 낮으면 OPEN, 그렇지 않으면 BLOCK
    // ─────────────────────────────────────────────────────────────────────────────
    private EdgeSpawnMode GuessEdgeMode(Bounds my)
    {
        bool leftBlock = false, rightBlock = false;

        float xTol = Mathf.Max(0.001f, edgeXSnapTolerance);
        float minDrop = Mathf.Max(0f, edgeMinDropY);

        float myLeft  = my.min.x;
        float myRight = my.max.x;
        float myTop   = my.max.y;

        foreach (var other in FindObjectsOfType<PlatformDecorator>())
        {
            if (!other || other == this || !other.targetCollider) continue;

            Bounds ob = other.targetCollider.bounds;
            float oLeft = ob.min.x, oRight = ob.max.x, oTop = ob.max.y;

            // 왼쪽 인접
            if (Mathf.Abs(oRight - myLeft) <= xTol)
            {
                float dy = myTop - oTop; // +면 내가 더 높음(이웃이 낮음)
                if (dy < minDrop) leftBlock = true; // 충분히 낮지 않으면 막힘
            }

            // 오른쪽 인접
            if (Mathf.Abs(oLeft - myRight) <= xTol)
            {
                float dy = myTop - oTop;
                if (dy < minDrop) rightBlock = true;
            }

            if (leftBlock && rightBlock) break;
        }

#if UNITY_EDITOR
        if (debugAutoEdges)
            Debug.Log($"[{name}] Probe L:{(leftBlock ? "BLOCK" : "OPEN")} R:{(rightBlock ? "BLOCK" : "OPEN")}  (minDrop:{minDrop}, xTol:{xTol})");
#endif

        if (!leftBlock && !rightBlock) return EdgeSpawnMode.Both;
        if (!leftBlock &&  rightBlock) return EdgeSpawnMode.LeftOnly;
        if ( leftBlock && !rightBlock) return EdgeSpawnMode.RightOnly;
        return EdgeSpawnMode.None;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!showAutoEdgeGizmos || !targetCollider) return;
        var b = targetCollider.bounds;
        float yTop = b.max.y;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(b.min.x, yTop - 0.5f, b.center.z),
                        new Vector3(b.min.x, yTop + 0.5f, b.center.z));
        Gizmos.DrawLine(new Vector3(b.max.x, yTop - 0.5f, b.center.z),
                        new Vector3(b.max.x, yTop + 0.5f, b.center.z));

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        float threshold = yTop - Mathf.Max(0, edgeMinDropY);
        Gizmos.DrawLine(new Vector3(b.min.x, threshold, b.center.z),
                        new Vector3(b.max.x, threshold, b.center.z));
    }
#endif

    // ─────────────────────────────────────────────────────────────────────────────
    // ★ 윈도우 연동: 기존 호출 시그니처 유지 (복구)
    // ─────────────────────────────────────────────────────────────────────────────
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
        float _rowHalfGapZ   // 윈도우는 절반 개념으로 넘겨옴 → 현재 rowGapZ에 그대로 대입
    )
    {
        propSet              = set;
        autoUpdate           = _autoUpdate;
        decorateThisPlatform = _decorate;

        edgeMode        = _edgeMode;
        autoDetectEdges = _autoDetectEdges;

        rowMode             = _rowMode;
        startOffsetX        = _startOffsetX;
        spacingX            = _spacingX;
        maxLengthX          = _maxLengthX;
        yOffsetOverride     = _yOffOverride;
        baseZOffsetOverride = _baseZOffOverride;

        // 현재 구현은 "centerZ ± rowGapZ"이므로, 윈도우에서 주는 절반 값을 그대로 사용
        rowGapZ = _rowHalfGapZ;

        Regenerate();
        EditorUtility.SetDirty(this);
    }
#endif
}
