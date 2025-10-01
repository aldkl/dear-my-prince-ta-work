using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public class FogLightManager : MonoBehaviour
{
    public static FogLightManager Instance { get; private set; }

    [Header("Selection Policy")]
    [SerializeField] private bool preferHigherPriority = true;
    [SerializeField] private bool tiebreakNearest = true;           // 우선순위가 같으면 플레이어와 더 가까운 존 선택
    [SerializeField] private float rebindPollSeconds = 0.5f;         // 텔포 후 짧게 폴링해서 박스 진입 시 교체

    [Header("Directional Light")]
    [SerializeField] private string directionalLightTag = "DirectionalLight";
    private Light dirLight;

    [Header("Global Fallback (optional)")]
    [Tooltip("없으면 베이스 스냅샷으로 복귀. 있으면 우선 이 볼륨 설정을 사용.")]
    [SerializeField] private bool useGlobalFallback = false;         // 전역 폴백 세팅을 쓸지
    [SerializeField] private FogLightSettingsSO globalFallback;      // 전역 폴백 타깃 세팅 (원하면 지정)

    private readonly HashSet<FogLightZone> _active = new();
    private FogLightZone _current;

    private Tween _tween;
    private float _lastDuration = 0.35f; // 마지막 전환 지속시간 (없으면 기본값)

    // ---- 전역 상태 스냅샷 ----
    private struct Snapshot
    {
        public bool fogEnabled;
        public float fogStart;
        public float fogEnd;
        public Color fogColor;

        public bool hasLight;
        public Color lightColor;
        public float lightIntensity;
        public Texture lightCookie;
    }

    private Snapshot _baseSnap;
    private bool _baseCaptured;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Directional Light 찾기
        var obj = GameObject.FindGameObjectWithTag(directionalLightTag);
        if (obj != null)
        {
            var l = obj.GetComponent<Light>();
            if (l != null && l.type == LightType.Directional) dirLight = l;
        }

        CaptureBaseSnapshot();
    }

    private void OnDestroy()
    {
        if (_tween != null && _tween.IsActive()) _tween.Kill();
        if (Instance == this) Instance = null;
    }

    private void CaptureBaseSnapshot()
    {
        _baseSnap.fogEnabled = RenderSettings.fog;
        _baseSnap.fogStart = RenderSettings.fogStartDistance;
        _baseSnap.fogEnd   = RenderSettings.fogEndDistance;
        _baseSnap.fogColor = RenderSettings.fogColor;

        if (dirLight != null)
        {
            _baseSnap.hasLight = true;
            _baseSnap.lightColor = dirLight.color;
            _baseSnap.lightIntensity = dirLight.intensity;
            _baseSnap.lightCookie = dirLight.cookie;
        }
        else _baseSnap.hasLight = false;

        _baseCaptured = true;
    }

    // ---- 외부 API ----
    public void NotifyEnter(FogLightZone zone)
    {
        if (zone == null) return;
        _active.Add(zone);
        SwitchToBest(zone.Settings.transitionDuration);
    }

    public void NotifyExit(FogLightZone zone)
    {
        if (zone == null) return;
        _active.Remove(zone);
        SwitchToBest(zone.Settings.transitionDuration);
    }

    // 텔포 후 현재 좌표 기준 재바인딩
    public IEnumerator RebindAfterTeleport(Transform player)
    {
        yield return new WaitForFixedUpdate();
        Physics.SyncTransforms();

        // OnTriggerStay 보정 전에 안전하게 한 번 스냅
        RebuildActiveSetByPosition(player.position);

        // 즉시 스위치 & 잠깐 폴링
        SwitchToBest(_lastDuration);

        float t = 0f;
        while (t < rebindPollSeconds)
        {
            yield return null;
            t += Time.unscaledDeltaTime;

            // 이동하면서 존에 들어갈 수 있으니 재평가
            RebuildActiveSetByPosition(player.position);
            SwitchToBest(_lastDuration);
        }
    }

    // ---- 내부 로직 ----
    private void RebuildActiveSetByPosition(Vector3 worldPos)
    {
        _active.Clear();
        foreach (var z in FogLightZone.All)
        {
            if (z == null || z.Region == null) continue;
            if (ContainsPoint(z.Region, worldPos)) _active.Add(z);
        }
    }

    private void SwitchToBest(float durationHint)
    {
        var best = PickBestZone();
        if (best == _current) return;

        _lastDuration = durationHint > 0f ? durationHint : _lastDuration;

        if (best == null)
        {
            // 존이 없을 때: 전역 폴백 > 베이스 스냅으로 복귀
            if (useGlobalFallback && globalFallback != null)
                ApplySettings(globalFallback, _lastDuration);
            else
                RestoreBase(_lastDuration);
            _current = null;
            return;
        }

        _current = best;
        ApplySettings(best.Settings, best.Settings.transitionDuration);
    }


    private FogLightZone PickBestZone()
    {
        if (_active.Count == 0) return null;

        TryGetPlayer(out var player);

        var ordered = _active
            .OrderByDescending(z => preferHigherPriority ? z.Priority : 0)  // 항상 IOrderedEnumerable 반환
            .ThenBy(z =>
            {
                if (!(tiebreakNearest && player != null)) return 0f;
                var p = player.position;
                var closest = z.Region.bounds.ClosestPoint(p);
                return (closest - p).sqrMagnitude;
            });

        return ordered.First();
    }

    private bool TryGetPlayer(out Transform player)
    {
        player = null;
        var bc = BattleController.Instance;
        if (bc == null) return false;
        player = bc.ReGetPlayer().transform;
        return player != null;
    }

    private static bool ContainsPoint(Collider col, Vector3 worldPos)
    {
        // 회전/스케일까지 포함한 OBB 판정
        if (col is BoxCollider box)
        {
            var local = box.transform.InverseTransformPoint(worldPos) - box.center;
            var half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x + 1e-4f &&
                   Mathf.Abs(local.y) <= half.y + 1e-4f &&
                   Mathf.Abs(local.z) <= half.z + 1e-4f;
        }
        // 다른 콜라이더라면 AABB 기준으로 근사
        return col.bounds.Contains(worldPos);
    }

    private void KillTween()
    {
        if (_tween != null && _tween.IsActive()) { _tween.Kill(); _tween = null; }
    }

    private void ApplySettings(FogLightSettingsSO target, float duration)
    {
        KillTween();

        if (target.enableFogOnTrigger) RenderSettings.fog = true;

        var seq = DOTween.Sequence();

        seq.Join(DOTween.To(() => RenderSettings.fogStartDistance,
                            v => RenderSettings.fogStartDistance = v,
                            target.fogStartDistance, duration)
                        .SetEase(target.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.fogEndDistance,
                            v => RenderSettings.fogEndDistance = v,
                            target.fogEndDistance, duration)
                        .SetEase(target.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.fogColor,
                            v => RenderSettings.fogColor = v,
                            target.fogColor, duration)
                        .SetEase(target.transitionCurve));

        if (dirLight != null)
        {
            seq.Join(dirLight.DOIntensity(target.lightIntensity, duration)
                             .SetEase(target.transitionCurve));
            seq.Join(dirLight.DOColor(target.lightColor, duration)
                             .SetEase(target.transitionCurve));

            // 쿠키는 트윈 완료 시 교체 (중간 프레임 간섭 방지)
            seq.OnComplete(() => { dirLight.cookie = target.cookie; });
        }

        _tween = seq;
    }

    private void RestoreBase(float duration)
    {
        if (!_baseCaptured) CaptureBaseSnapshot();
        KillTween();

        var seq = DOTween.Sequence();

        seq.Join(DOTween.To(() => RenderSettings.fogStartDistance,
                            v => RenderSettings.fogStartDistance = v,
                            _baseSnap.fogStart, duration));
        seq.Join(DOTween.To(() => RenderSettings.fogEndDistance,
                            v => RenderSettings.fogEndDistance = v,
                            _baseSnap.fogEnd, duration));
        seq.Join(DOTween.To(() => RenderSettings.fogColor,
                            v => RenderSettings.fogColor = v,
                            _baseSnap.fogColor, duration));

        if (dirLight != null && _baseSnap.hasLight)
        {
            seq.Join(dirLight.DOIntensity(_baseSnap.lightIntensity, duration));
            seq.Join(dirLight.DOColor(_baseSnap.lightColor, duration));
            seq.OnComplete(() =>
            {
                RenderSettings.fog = _baseSnap.fogEnabled;
                dirLight.cookie = _baseSnap.lightCookie;
            });
        }
        else
        {
            seq.OnComplete(() => { RenderSettings.fog = _baseSnap.fogEnabled; });
        }

        _tween = seq;
    }
}
