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

    public enum MiddleYFlipTarget
    {
        None, Front, Back, Both
    }
// enum 영역에 추가
    public enum VerticalSeamYFlipTarget
    {
        None, Left, Right, Both
    }

    public enum RowMode
    {
        SingleFront,
        SingleBack,
        DoubleFrontAndBack
    }

    [Header("Refs")] [SerializeField] private BoxCollider targetCollider;
    [SerializeField] private PlatformPropSet propSet;

    [Header("Core Toggles")] [SerializeField]
    private bool decorateThisPlatform = true;

    [SerializeField] private bool autoUpdate = true;
   
    [Header("Middle Y Flip")]
    [SerializeField] private MiddleYFlipTarget middleYFlip = MiddleYFlipTarget.None;
    [Header("Vertical Seam Y Flip")]
    [SerializeField] private VerticalSeamYFlipTarget verticalSeamYFlip = VerticalSeamYFlipTarget.None;
    [Header("Row Layout")] [SerializeField]
    private RowMode rowMode = RowMode.DoubleFrontAndBack;

    [Tooltip("frontZ = centerZ - rowGapZ,  backZ = centerZ + rowGapZ")] [SerializeField]
    private float rowGapZ = 0.5f;

    [Header("Length / Horizontal Layout")] [Tooltip("왼쪽에서 얼마나 띄우고 시작할지 (플랫폼 로컬 X 거리)")] [SerializeField]
    private float startOffsetX = 0f;

    [Tooltip("원하는 기본 간격(폭). 끝까지 맞추기 위해 약간 보정됨")] [SerializeField]
    private float spacingX = 1f;

    [Tooltip("-1이면 콜라이더 폭 사용, 그 외엔 고정 길이 (플랫폼 로컬 X 기준)")] [SerializeField]
    private float maxLengthX = -1f;

    [Tooltip("행 전체 길이를 좌/우로 이만큼씩 더 늘리거나 줄임")] [SerializeField]
    private float edgePadX = 0f;

    [Tooltip("vertical seam(\"|\")만 좌/우로 별도 이동")] [SerializeField]
    private float seamPadX = 0f;

    [Header("Vertical / Depth Offsets")] [Tooltip("경사면 법선(upDir) 방향으로 뜨는 높이. NaN이면 SO 기본값")] [SerializeField]
    private float yOffsetOverride = float.NaN;

    [Tooltip("기준 Z 오프셋. NaN이면 SO 기본값")] [SerializeField]
    private float baseZOffsetOverride = float.NaN;

    [Header("Edge Detection / Caps")] [SerializeField]
    private bool autoDetectEdges = false;

    [SerializeField] private EdgeSpawnMode edgeMode = EdgeSpawnMode.Both;

    [Tooltip("X축 인접 허용 오차(월드)")] [SerializeField]
    private float edgeXSnapTolerance = 0.06f;

    [Tooltip("이웃 상단이 이 값 이상 낮아야 열린 것으로 간주(월드 Y)")] [SerializeField]
    private float edgeMinDropY = 0.15f;

    [SerializeField] private bool debugAutoEdges = false;
    [SerializeField] private bool showAutoEdgeGizmos = false;

    [Header("Layering / Generated Root")] [Tooltip("생성 루트 기본 이름(여러 레이어가 있어도 공통 prefix)")] [SerializeField]
    private string rootBaseName = "__DECOR_GENERATED__";

    [Tooltip("레이어 식별 태그. 루트 이름은 'Base + _ + Tag'가 됨")] [SerializeField]
    private string layerTag = ""; // 예: "L1", "GrassTop"

    public string LayerTag => layerTag;

    [Tooltip("이 레이어에서 세로 이음새(\"|\")를 생성할지")] [SerializeField]
    private bool spawnVerticalSeams = true;

    [SerializeField, HideInInspector] private Transform generatedRoot;

    [Header("Random")] [SerializeField] private bool lockRandomSeed = false;
    [SerializeField] private int randomSeed = 0;

    private string RootName => string.IsNullOrEmpty(layerTag) ? rootBaseName : $"{rootBaseName}{layerTag}";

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

        if (!propSet || !targetCollider) return;

        // AABB (오토엣지용)
        Bounds aabb = targetCollider.bounds;

        // ── 0) 경사진 플랫폼의 윗 엣지 라인 계산 ──────────────────────
        var bc = targetCollider;
        var tr = bc.transform;

        Vector3 localCenter = bc.center;
        Vector3 half = bc.size * 0.5f;

        // 윗 엣지 좌/우 (로컬 Y=+half.y, Z=0)
        Vector3 leftTopLocal = localCenter + new Vector3(-half.x, +half.y, 0f);
        Vector3 rightTopLocal = localCenter + new Vector3(+half.x, +half.y, 0f);
        Vector3 leftTopWorld = tr.TransformPoint(leftTopLocal);
        Vector3 rightTopWorld = tr.TransformPoint(rightTopLocal);

        Vector3 alongDir = (rightTopWorld - leftTopWorld).normalized; // 로컬 +X방향(경사 따라감)
        float colliderLen = Vector3.Distance(rightTopWorld, leftTopWorld);
        Vector3 upDir = tr.up; // 경사면 법선
        Vector3 worldCenter = tr.TransformPoint(localCenter);

        // ── 1) 좌/우 에지 및 길이 ────────────────────────────────────
        float wantedLen;
        Vector3 leftEdgeWorld, rightEdgeWorld;
        if (maxLengthX < 0f)
        {
            wantedLen = colliderLen + edgePadX * 2f;
            leftEdgeWorld = leftTopWorld - alongDir * edgePadX;
            rightEdgeWorld = rightTopWorld + alongDir * edgePadX;
        }
        else
        {
            wantedLen = maxLengthX;
            leftEdgeWorld = leftTopWorld;
            rightEdgeWorld = leftEdgeWorld + alongDir * wantedLen;
        }

        // ── 2) spacing / 개수 / 첫 타일 중심 ─────────────────────────
        float desiredSpacing = Mathf.Max(0.0001f, spacingX);
        int tileCount = Mathf.Max(1, Mathf.RoundToInt(wantedLen / desiredSpacing));
        float actualSpacing = wantedLen / tileCount;
        float firstTileDistFromLeft = startOffsetX + actualSpacing * 0.5f;

        // ── 3) 높이 & Z 라인 ─────────────────────────────────────────
        float yOff = float.IsNaN(yOffsetOverride) ? propSet.defaultYOffset : yOffsetOverride;
        float zBaseOff = float.IsNaN(baseZOffsetOverride) ? propSet.defaultZOffset : baseZOffsetOverride;

        float centerZ = worldCenter.z + zBaseOff;
        float frontZ = centerZ - rowGapZ; // front(카메라쪽)
        float backZ = centerZ + rowGapZ; // back(멀리쪽)

        // ── 4) 생성 루트 정리 ───────────────────────────────────────
        EnsureGeneratedRoot();
        ClearChildren(generatedRoot);

        // ── 5) 엣지 모드 결정 ────────────────────────────────────────
        // finalEdgeMode: 오토(GuessEdgeMode) or 수동(edgeMode)
        EdgeSpawnMode finalEdgeMode = autoDetectEdges ? GuessEdgeMode(aabb) : edgeMode;

#if UNITY_EDITOR
        if (debugAutoEdges)
            Debug.Log($"[{name}] AutoEdges -> {finalEdgeMode} (auto:{autoDetectEdges})", this);
#endif

        // ── 6) 랜덤 시드 잠그기 ─────────────────────────────────────
        Random.State oldState = Random.state;
        if (lockRandomSeed) Random.InitState(randomSeed);

        // ── 7) 세로 이음새("|") 배치
        // spawnVerticalSeams == true 라면,
        // finalEdgeMode에 따라 열린 방향(LeftOnly / RightOnly / Both)에만 생성.
        // spawnVerticalSeams == false 이면 seam 자체를 스폰하지 않는다.
        if (spawnVerticalSeams && propSet.verticalSeamPrefab)
        {
            Vector3 seamLeftXY = leftTopWorld - alongDir * seamPadX + upDir * yOff;
            Vector3 seamRightXY = rightTopWorld + alongDir * seamPadX + upDir * yOff;

            SpawnVerticalSeams(seamLeftXY, seamRightXY, centerZ, finalEdgeMode, tr.rotation);
        }

        // ── 8) 앞/뒤 줄 타일+코너 스폰 ──────────────────────────────
        switch (rowMode)
        {
            case RowMode.SingleFront:
                SpawnFullRow(leftEdgeWorld, firstTileDistFromLeft, actualSpacing, tileCount,
                    yOff, frontZ, finalEdgeMode, true,
                    alongDir, upDir, tr.rotation);
                break;

            case RowMode.SingleBack:
                SpawnFullRow(leftEdgeWorld, firstTileDistFromLeft, actualSpacing, tileCount,
                    yOff, backZ, finalEdgeMode, false,
                    alongDir, upDir, tr.rotation);
                break;

            case RowMode.DoubleFrontAndBack:
                SpawnFullRow(leftEdgeWorld, firstTileDistFromLeft, actualSpacing, tileCount,
                    yOff, frontZ, finalEdgeMode, true,
                    alongDir, upDir, tr.rotation);

                SpawnFullRow(leftEdgeWorld, firstTileDistFromLeft, actualSpacing, tileCount,
                    yOff, backZ, finalEdgeMode, false,
                    alongDir, upDir, tr.rotation);
                break;
        }

        // ── 9) 랜덤 시드 복구 ───────────────────────────────────────
        Random.state = oldState;
    }

    [ContextMenu("Clear Generated")]
    public void ClearGenerated()
    {
        if (generatedRoot) ClearChildren(generatedRoot);
    }

    // ───────────────────────────────────────────────────────────────
    // 스폰 유틸
    // ───────────────────────────────────────────────────────────────

    /// <summary>
    /// vertical seam("|")을 한 번만 스폰한다.
    /// finalEdgeMode에 따라 왼쪽/오른쪽 각각 조건부로 생성한다.
    /// (중복 생성 없음)
    /// </summary>
// SpawnVerticalSeams 수정: 좌/우 각각 플립 여부 적용
    private void SpawnVerticalSeams(
        Vector3 seamLeftXY,
        Vector3 seamRightXY,
        float seamZ,
        EdgeSpawnMode finalEdgeMode,
        Quaternion baseRotation
    )
    {
        bool openLeft  = (finalEdgeMode == EdgeSpawnMode.Both || finalEdgeMode == EdgeSpawnMode.LeftOnly);
        bool openRight = (finalEdgeMode == EdgeSpawnMode.Both || finalEdgeMode == EdgeSpawnMode.RightOnly);

        bool flipLeft  = (verticalSeamYFlip == VerticalSeamYFlipTarget.Left || verticalSeamYFlip == VerticalSeamYFlipTarget.Both);
        bool flipRight = (verticalSeamYFlip == VerticalSeamYFlipTarget.Right || verticalSeamYFlip == VerticalSeamYFlipTarget.Both);

        if (openLeft)
        {
            Vector3 posL = new Vector3(seamLeftXY.x, seamLeftXY.y, seamZ);
            SpawnOne(propSet.verticalSeamPrefab, posL, baseRotation, -1, flipLeft);
        }

        if (openRight)
        {
            Vector3 posR = new Vector3(seamRightXY.x, seamRightXY.y, seamZ);
            SpawnOne(propSet.verticalSeamPrefab, posR, baseRotation, -2, flipRight);
        }
    }


    private void SpawnFullRow(
        Vector3 leftEdgeWorld,
        float firstTileDistFromLeft,
        float spacingDist,
        int tileCount,
        float yOff,
        float rowZ,
        EdgeSpawnMode finalEdgeMode,
        bool isFrontRow,
        Vector3 alongDir,
        Vector3 upDir,
        Quaternion baseRotation
    )
    {
        bool openLeft  = (finalEdgeMode == EdgeSpawnMode.Both || finalEdgeMode == EdgeSpawnMode.LeftOnly);
        bool openRight = (finalEdgeMode == EdgeSpawnMode.Both || finalEdgeMode == EdgeSpawnMode.RightOnly);

        // ★ 어떤 줄의 Middle을 뒤집을지 결정
        bool yFlipForMiddle =
            (middleYFlip == MiddleYFlipTarget.Both) ||
            (middleYFlip == MiddleYFlipTarget.Front && isFrontRow) ||
            (middleYFlip == MiddleYFlipTarget.Back  && !isFrontRow);

        for (int i = 0; i < tileCount; i++)
        {
            float dist = firstTileDistFromLeft + spacingDist * i;
            Vector3 linePoint   = leftEdgeWorld + alongDir * dist;
            Vector3 liftedPoint = linePoint + upDir * yOff;
            Vector3 finalPos    = new Vector3(liftedPoint.x, liftedPoint.y, rowZ);

            bool isFirst = (i == 0);
            bool isLast  = (i == tileCount - 1);

            GameObject prefab = null;
            bool flipThis = false; // ★ 기본은 회전 안 함

            if (isFirst && openLeft)
            {
                prefab = isFrontRow ? propSet.leftFrontCornerPrefab : propSet.leftBackCornerPrefab;
            }
            else if (isLast && openRight)
            {
                prefab = isFrontRow ? propSet.rightFrontCornerPrefab : propSet.rightBackCornerPrefab;
            }
            else
            {
                // ★ Middle만 회전 대상
                prefab = PickMiddlePrefab();
                flipThis = yFlipForMiddle;
            }

            if (!prefab) continue;
            SpawnOne(prefab, finalPos, baseRotation, i, flipThis); // ★ 적용
        }
    }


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
                float wi = Mathf.Max(0f, weights[i]);
                w[i] = wi;
                total += wi;
            }

            if (total <= 0f)
            {
                for (int i = 0; i < count; i++) w[i] = 1f;
                total = count;
            }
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

    private void SpawnOne(GameObject prefab, Vector3 worldPos, Quaternion baseRotation, int indexForName, bool yFlipLocal = false)
    {
        Quaternion rot = baseRotation * prefab.transform.rotation;
        Vector3 desiredWorldScale = prefab.transform.localScale;
        if (yFlipLocal) rot = Quaternion.Euler(0f, 180f, 0f) * rot;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, generatedRoot);
            go.transform.SetPositionAndRotation(worldPos, rot);
            ApplyWorldScale(go.transform, desiredWorldScale);
            go.name = prefab.name + "_" + indexForName;
            return;
        }
#endif
        GameObject inst = Object.Instantiate(prefab, worldPos, rot, generatedRoot);
        ApplyWorldScale(inst.transform, desiredWorldScale);
        inst.name = prefab.name + "_" + indexForName;
    }

    private void ApplyWorldScale(Transform t, Vector3 desiredWorldScale)
    {
        if (!generatedRoot) return;
        Vector3 parentLossy = generatedRoot.lossyScale;
        t.localScale = new Vector3(
            parentLossy.x == 0f ? 1f : desiredWorldScale.x / parentLossy.x,
            parentLossy.y == 0f ? 1f : desiredWorldScale.y / parentLossy.y,
            parentLossy.z == 0f ? 1f : desiredWorldScale.z / parentLossy.z
        );
    }

    private void EnsureGeneratedRoot()
    {
        string wantName = RootName;
        if (generatedRoot && generatedRoot.name != wantName)
        {
            generatedRoot.name = wantName;
            return;
        }

        if (generatedRoot) return;

        Transform found = transform.Find(wantName);
        if (found) generatedRoot = found;
        else
        {
            GameObject go = new GameObject(wantName);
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
            else Object.Destroy(g);
#else
            Object.Destroy(g);
#endif
        }
    }

    private EdgeSpawnMode GuessEdgeMode(Bounds my)
    {
        bool leftBlocked = false, rightBlocked = false;
        float xTol = Mathf.Max(0.0001f, edgeXSnapTolerance);
        float minDrop = Mathf.Max(0f, edgeMinDropY);
        
        float myLeft = my.min.x, myRight = my.max.x, myTop = my.max.y;

        foreach (var o in FindObjectsOfType<PlatformDecorator>())
        {
            if (!o || o == this || !o.targetCollider) continue;
            Bounds b = o.targetCollider.bounds;
            float oLeft = b.min.x, oRight = b.max.x, oTop = b.max.y;
            
            
            if (Mathf.Abs(oRight - myLeft) <= xTol)
            {
                float dy = myTop - oTop;
                if (dy < minDrop) leftBlocked = true;
            }

            if (Mathf.Abs(oLeft - myRight) <= xTol)
            {
                float dy = myTop - oTop;
                if (dy < minDrop) rightBlocked = true;
            }

            if (leftBlocked && rightBlocked) break;
        }

#if UNITY_EDITOR
        if (debugAutoEdges)
            Debug.Log(
                $"[{name}] Probe L:{(leftBlocked ? "BLOCK" : "OPEN")} R:{(rightBlocked ? "BLOCK" : "OPEN")}  minDrop:{minDrop} xTol:{xTol}",
                this);
#endif

        if (!leftBlocked && !rightBlocked) return EdgeSpawnMode.Both;
        if (!leftBlocked && rightBlocked) return EdgeSpawnMode.LeftOnly;
        if (leftBlocked && !rightBlocked) return EdgeSpawnMode.RightOnly;
        return EdgeSpawnMode.None;
    }



#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!showAutoEdgeGizmos || !targetCollider) return;
        Bounds b = targetCollider.bounds;
        float yTop = b.max.y;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(b.min.x, yTop - 0.5f, b.center.z),
            new Vector3(b.min.x, yTop + 0.5f, b.center.z));
        Gizmos.DrawLine(new Vector3(b.max.x, yTop - 0.5f, b.center.z),
            new Vector3(b.max.x, yTop + 0.5f, b.center.z));

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        float th = yTop - Mathf.Max(0f, edgeMinDropY);
        Gizmos.DrawLine(new Vector3(b.min.x, th, b.center.z),
            new Vector3(b.max.x, th, b.center.z));
    }
#endif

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
        int _randomSeed,
        string _layerTag,
        bool _spawnVerticalSeams,
        MiddleYFlipTarget _middleYFlip,
        VerticalSeamYFlipTarget _verticalSeamYFlip
    )
    {
        propSet = _set;
        autoUpdate = _autoUpdate;
        decorateThisPlatform = _decorateThisPlatform;

        edgeMode = _edgeMode;
        autoDetectEdges = _autoDetectEdges;

        rowMode = _rowMode;
        startOffsetX = _startOffsetX;
        spacingX = _spacingX;
        maxLengthX = _maxLengthX;
        edgePadX = _edgePadX;
        seamPadX = _seamPadX;
        yOffsetOverride = _yOffsetOverride;
        baseZOffsetOverride = _baseZOffsetOverride;
        rowGapZ = _rowGapZ;

        edgeXSnapTolerance = _edgeXSnapTolerance;
        edgeMinDropY = _edgeMinDropY;
        debugAutoEdges = _debugAutoEdges;
        showAutoEdgeGizmos = _showAutoEdgeGizmos;

        lockRandomSeed = _lockRandomSeed;
        randomSeed = _randomSeed;

        layerTag = _layerTag;
        spawnVerticalSeams = _spawnVerticalSeams;
        
        middleYFlip = _middleYFlip;
        verticalSeamYFlip = _verticalSeamYFlip;
        
        if (!targetCollider) targetCollider = GetComponent<BoxCollider>();
        EnsureGeneratedRoot();
        Regenerate();

        EditorUtility.SetDirty(this);
    }
#endif
}