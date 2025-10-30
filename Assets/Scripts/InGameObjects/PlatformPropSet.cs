using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Level/Platform Prop Set")]
public class PlatformPropSet : ScriptableObject
{
    [Header("Middle Variants (Random Pick)")]
    [Tooltip("가운데(일반) 타일 후보들. 무작위로 뽑혀서 줄을 채운다.")]
    public List<GameObject> middlePrefabs = new List<GameObject>();

    [Tooltip("중간 타일 가중치. middlePrefabs와 같은 길이를 권장. 비어있거나 길이가 다르면 모두 1로 취급.")]
    public List<float> middlePrefabWeights = new List<float>();

    [Header("Connection Pieces")]
    [Tooltip("좌/우 끝에 중앙 Z라인 상에서 세로로 세우는 '|' 조각")]
    public GameObject verticalSeamPrefab;

    [Tooltip("왼쪽 끝, FRONT 줄용 코너 (예: 'ㄴ')")
    ]
    public GameObject leftFrontCornerPrefab;

    [Tooltip("왼쪽 끝, BACK 줄용 코너")]
    public GameObject leftBackCornerPrefab;

    [Tooltip("오른쪽 끝, FRONT 줄용 코너 (예: '┘' 느낌)")]
    public GameObject rightFrontCornerPrefab;

    [Tooltip("오른쪽 끝, BACK 줄용 코너")]
    public GameObject rightBackCornerPrefab;

    [Header("Default Layout / Horizontal")]
    [Tooltip("기본 startOffsetX")]
    public float defaultStartOffsetX = 0f;

    [Tooltip("기본 spacingX (타일 간격 / 폭)")]
    public float defaultSpacingX = 1f;

    [Tooltip("기본 maxLengthX (-1이면 콜라이더 폭 사용)")]
    public float defaultMaxLengthX = -1f;

    [Tooltip("기본 edgePadX (행 전체 좌우 연장)")]
    public float defaultEdgePadX = 0f;

    [Tooltip("기본 seamPadX (vertical seam만 따로 더 벌리거나 줄임)")]
    public float defaultSeamPadX = 0f;

    [Header("Default Vertical / Depth")]
    [Tooltip("기본 Y 오프셋(장식이 플랫폼 위로 얼마나 뜨는지)")]
    public float defaultYOffset = 0f;

    [Tooltip("기본 Z 오프셋(장식의 기준 Z 라인)")]
    public float defaultZOffset = 0f;

    [Tooltip("기본 rowGapZ (centerZ ± rowGapZ 로 앞/뒤 줄 분리)")]
    public float defaultRowGapZ = 0.5f;

    [Header("Default Modes")]
    [Tooltip("기본 RowMode")]
    public PlatformDecorator.RowMode defaultRowMode =
        PlatformDecorator.RowMode.DoubleFrontAndBack;

    [Tooltip("기본 EdgeMode (autoDetectEdges 껐을 때 사용)")]
    public PlatformDecorator.EdgeSpawnMode defaultEdgeMode =
        PlatformDecorator.EdgeSpawnMode.Both;

    [Tooltip("기본 autoDetectEdges 여부")]
    public bool defaultAutoDetectEdges = false;
    
    [Tooltip("기본 Middle Y Flip (Front/Back)")]
    public PlatformDecorator.MiddleYFlipTarget defaultMiddleYFlipTarget =
        PlatformDecorator.MiddleYFlipTarget.None;

    [Tooltip("기본 Vertical Seam Y Flip (Left/Right)")]
    public PlatformDecorator.VerticalSeamYFlipTarget defaultVerticalSeamYFlipTarget =
        PlatformDecorator.VerticalSeamYFlipTarget.None;

    [Header("Default Edge Detect Tunables")]
    [Tooltip("기본 edgeXSnapTolerance (X축 인접 허용 오차)")]
    public float defaultEdgeXSnapTolerance = 0.06f;

    [Tooltip("기본 edgeMinDropY (이웃이 이만큼 낮아야 열린 쪽으로 간주)")]
    public float defaultEdgeMinDropY = 0.15f;

    [Tooltip("기본 debugAutoEdges 로그 출력 여부")]
    public bool defaultDebugAutoEdges = false;

    [Tooltip("기본 showAutoEdgeGizmos (씬 기즈모 표시)")]
    public bool defaultShowAutoEdgeGizmos = false;

    [Header("Default Random / Utility")]
    [Tooltip("기본 AutoUpdate")]
    public bool defaultAutoUpdate = true;

    [Tooltip("기본 DecorateThisPlatform (true면 실제로 깔림)")]
    public bool defaultDecorateNow = true;

    [Tooltip("랜덤 고정 여부 기본값")]
    public bool defaultLockRandomSeed = false;

    [Tooltip("랜덤 시드 기본값")]
    public int defaultRandomSeed = 0;
}
