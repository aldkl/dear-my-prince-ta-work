using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

public class FogLightManager : MonoBehaviour
{
    public static FogLightManager Instance { get; private set; }

    [Header("Selection Policy")]
    [SerializeField] private bool  preferHigherPriority = true;
    [SerializeField] private bool  tiebreakNearest      = true;
    [SerializeField] private float rebindPollSeconds    = 0.5f;

    [Header("Directional Light")]
    [SerializeField] private string directionalLightTag = "DirectionalLight";
    private Light dirLight;

    [Header("Global Fallback (optional)")]
    [Tooltip("없으면 베이스 스냅샷으로 복귀. 있으면 우선 이 볼륨 설정을 사용.")]
    [SerializeField] private bool useGlobalFallback = false;
    [SerializeField] private FogLightSettingsSO globalFallback;

    private readonly HashSet<FogLightZone> _active = new();
    private FogLightZone _current;

    private Tween _tween;
    private float _lastDuration = 0.35f;

    // ---- 스냅샷 ----
    private struct Snapshot
    {
        // Fog
        public bool  fogEnabled;
        public float fogStart;
        public float fogEnd;
        public Color fogColor;

        // Dir Light
        public bool   hasLight;
        public Color  lightColor;
        public float  lightIntensity;
        public Texture lightCookie;

        // Environment Lighting (Ambient)
        public AmbientMode ambientMode;
        public Color ambientSky;
        public Color ambientEq;
        public Color ambientGround;
        public Color ambientFlat;
        public float ambientIntensity;
    }

    private Snapshot _baseSnap;
    private bool _baseCaptured;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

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
        // Fog
        _baseSnap.fogEnabled = RenderSettings.fog;
        _baseSnap.fogStart   = RenderSettings.fogStartDistance;
        _baseSnap.fogEnd     = RenderSettings.fogEndDistance;
        _baseSnap.fogColor   = RenderSettings.fogColor;

        // Dir Light
        if (dirLight != null)
        {
            _baseSnap.hasLight       = true;
            _baseSnap.lightColor     = dirLight.color;
            _baseSnap.lightIntensity = dirLight.intensity;
            _baseSnap.lightCookie    = dirLight.cookie;
        }
        else _baseSnap.hasLight = false;

        // Environment Lighting (Ambient)
        _baseSnap.ambientMode      = RenderSettings.ambientMode;
        _baseSnap.ambientSky       = RenderSettings.ambientSkyColor;
        _baseSnap.ambientEq        = RenderSettings.ambientEquatorColor;
        _baseSnap.ambientGround    = RenderSettings.ambientGroundColor;
        _baseSnap.ambientFlat      = RenderSettings.ambientLight;
        _baseSnap.ambientIntensity = RenderSettings.ambientIntensity;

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

    public IEnumerator RebindAfterTeleport(Transform player)
    {
        yield return new WaitForFixedUpdate();
        Physics.SyncTransforms();

        RebuildActiveSetByPosition(player.position);
        SwitchToBest(_lastDuration);

        float t = 0f;
        while (t < rebindPollSeconds)
        {
            yield return null;
            t += Time.unscaledDeltaTime;

            RebuildActiveSetByPosition(player.position);
            SwitchToBest(_lastDuration);
        }
    }

    // ---- 내부 ----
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
            .OrderByDescending(z => preferHigherPriority ? z.Priority : 0)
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
        var reGotPlayer = bc.ReGetPlayer();
        if (reGotPlayer == null) return false;
        player = reGotPlayer.transform;
        return player != null;
    }

    private static bool ContainsPoint(Collider col, Vector3 worldPos)
    {
        if (col is BoxCollider box)
        {
            var local = box.transform.InverseTransformPoint(worldPos) - box.center;
            var half  = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x + 1e-4f &&
                   Mathf.Abs(local.y) <= half.y + 1e-4f &&
                   Mathf.Abs(local.z) <= half.z + 1e-4f;
        }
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

        // 미리 Ambient 모드 지정(이 모드의 값이 화면에 반영됨)
        RenderSettings.ambientMode = target.ambientMode;

        var seq = DOTween.Sequence();

        // Fog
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

        // Environment Lighting (모드에 상관 없이 안전하게 모두 트윈)
        seq.Join(DOTween.To(() => RenderSettings.ambientSkyColor,
                            v => RenderSettings.ambientSkyColor = v,
                            target.ambientSkyColor, duration)
                        .SetEase(target.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.ambientEquatorColor,
                            v => RenderSettings.ambientEquatorColor = v,
                            target.ambientEquatorColor, duration)
                        .SetEase(target.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.ambientGroundColor,
                            v => RenderSettings.ambientGroundColor = v,
                            target.ambientGroundColor, duration)
                        .SetEase(target.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.ambientLight,
                            v => RenderSettings.ambientLight = v,
                            target.ambientLight, duration)
                        .SetEase(target.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.ambientIntensity,
                            v => RenderSettings.ambientIntensity = v,
                            target.ambientIntensity, duration)
                        .SetEase(target.transitionCurve));

        // Directional Light
        if (dirLight != null)
        {
            seq.Join(dirLight.DOIntensity(target.lightIntensity, duration)
                             .SetEase(target.transitionCurve));
            seq.Join(dirLight.DOColor(target.lightColor, duration)
                             .SetEase(target.transitionCurve));
            seq.OnComplete(() => { dirLight.cookie = target.cookie; });
        }

        _tween = seq;
    }

    private void RestoreBase(float duration)
    {
        if (!_baseCaptured) CaptureBaseSnapshot();
        KillTween();

        // 모드 복귀는 완료 시점에 맞춰 변경(중간 전환 부드럽게)
        var seq = DOTween.Sequence();

        // Fog
        seq.Join(DOTween.To(() => RenderSettings.fogStartDistance,
                            v => RenderSettings.fogStartDistance = v,
                            _baseSnap.fogStart, duration));
        seq.Join(DOTween.To(() => RenderSettings.fogEndDistance,
                            v => RenderSettings.fogEndDistance = v,
                            _baseSnap.fogEnd, duration));
        seq.Join(DOTween.To(() => RenderSettings.fogColor,
                            v => RenderSettings.fogColor = v,
                            _baseSnap.fogColor, duration));

        // Environment Lighting
        seq.Join(DOTween.To(() => RenderSettings.ambientSkyColor,
                            v => RenderSettings.ambientSkyColor = v,
                            _baseSnap.ambientSky, duration));
        seq.Join(DOTween.To(() => RenderSettings.ambientEquatorColor,
                            v => RenderSettings.ambientEquatorColor = v,
                            _baseSnap.ambientEq, duration));
        seq.Join(DOTween.To(() => RenderSettings.ambientGroundColor,
                            v => RenderSettings.ambientGroundColor = v,
                            _baseSnap.ambientGround, duration));
        seq.Join(DOTween.To(() => RenderSettings.ambientLight,
                            v => RenderSettings.ambientLight = v,
                            _baseSnap.ambientFlat, duration));
        seq.Join(DOTween.To(() => RenderSettings.ambientIntensity,
                            v => RenderSettings.ambientIntensity = v,
                            _baseSnap.ambientIntensity, duration));

        if (dirLight != null && _baseSnap.hasLight)
        {
            seq.Join(dirLight.DOIntensity(_baseSnap.lightIntensity, duration));
            seq.Join(dirLight.DOColor(_baseSnap.lightColor, duration));
            seq.OnComplete(() =>
            {
                RenderSettings.fog = _baseSnap.fogEnabled;
                dirLight.cookie    = _baseSnap.lightCookie;
                RenderSettings.ambientMode = _baseSnap.ambientMode;
            });
        }
        else
        {
            seq.OnComplete(() =>
            {
                RenderSettings.fog         = _baseSnap.fogEnabled;
                RenderSettings.ambientMode = _baseSnap.ambientMode;
            });
        }

        _tween = seq;
    }
}
