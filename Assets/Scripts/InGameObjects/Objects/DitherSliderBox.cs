using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

[RequireComponent(typeof(Collider))]
public class DitherSliderBox : MonoBehaviour
{
    [Header("Targets (optional)")]
    [Tooltip("비워두면 이 오브젝트의 자식들에서 Renderer를 자동으로 찾습니다.")]
    [SerializeField] private List<Renderer> targets = new List<Renderer>();

    [Header("Tween Settings")]
    [SerializeField, Min(0f)] private float duration = 0.35f;
    [SerializeField] private AnimationCurve curve = null; // 인스펙터에서 커브 편집

    [Header("Inspector Toggle")]
    [Tooltip("_UseDitherSlide를 인스펙터 토글로 유지/반영합니다. (실행 시 자동 적용)")]
    [SerializeField] private bool enableUseDitherSlideInInspector = true;

    private static readonly int ID_DitherSlider   = Shader.PropertyToID("_DitherSlider");
    private static readonly int ID_UseDitherSlide = Shader.PropertyToID("_UseDitherSlide");

    // 인스턴싱된 머티리얼 캐시
    private readonly Dictionary<Renderer, Material[]> _instanced = new Dictionary<Renderer, Material[]>();

    private Tween _tween;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;         // 트리거 권장
        AutoCollectTargets();
    }

    private void Awake()
    {
        if (targets == null || targets.Count == 0) AutoCollectTargets();
        if (curve == null) curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        EnsureInstancedMaterials();   // ← 여기서 실제 인스턴싱

        // 인스펙터 토글을 실행 시 즉시 반영(휴먼 에러 방지)
        ApplyToggleToAll(enableUseDitherSlideInInspector ? 1f : 0f);
    }

    // 에디터에서 값 바꿔도 불필요한 인스턴싱을 막기 위해 여기선 적용하지 않음
    private void OnValidate()
    {
        if (curve == null) curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    }

    private void OnDestroy()
    {
        _tween?.Kill();
        // 생성한 머티리얼 인스턴스 정리(에디터 메모리 누수 방지)
        foreach (var kv in _instanced)
        {
            var mats = kv.Value;
            if (mats == null) continue;
            foreach (var m in mats)
            {
                if (m == null) continue;
#if UNITY_EDITOR
                if (!Application.isPlaying) DestroyImmediate(m);
                else Destroy(m);
#else
                Destroy(m);
#endif
            }
        }
        _instanced.Clear();
    }

    private void AutoCollectTargets()
    {
        targets = new List<Renderer>(GetComponentsInChildren<Renderer>(true));
    }

    private void EnsureInstancedMaterials()
    {
        // 각 Renderer에 대해 .materials 접근 → 개별 인스턴스 생성
        foreach (var r in targets)
        {
            if (r == null) continue;
            if (_instanced.ContainsKey(r)) continue;

            // 주의: r.materials 접근은 매번 새 인스턴스를 만들 수 있으니 한 번만 호출/보관
            var mats = r.materials;   // ← 여기서 인스턴싱 발생
            _instanced[r] = mats;
            // 필요 시 재할당해 명시적으로 고정
            r.materials = mats;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        EnsureInstancedMaterials();
        // 효과 강제 ON
        ApplyToggleToAll(1f);

        // 들어가면 1 -> 0
        StartTween(1f, 0f);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        EnsureInstancedMaterials();
        // 나갈 때도 트윈 표시 위해 ON 유지
        ApplyToggleToAll(1f);

        // 나가면 0 -> 1
        StartTween(0f, 1f);
    }

    private void StartTween(float from, float to)
    {
        _tween?.Kill();

        float current = from;
        _tween = DOTween.To(() => current, v =>
        {
            current = v;
            ApplySliderToAll(v);
        }, to, duration)
        .SetEase(curve); // AnimationCurve 사용
    }

    private void ApplySliderToAll(float value)
    {
        foreach (var kv in _instanced)
        {
            var mats = kv.Value;
            if (mats == null) continue;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                if (m.HasProperty(ID_DitherSlider))
                    m.SetFloat(ID_DitherSlider, value);
            }
        }
    }

    private void ApplyToggleToAll(float value)
    {
        foreach (var kv in _instanced)
        {
            var mats = kv.Value;
            if (mats == null) continue;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                if (m.HasProperty(ID_UseDitherSlide))
                    m.SetFloat(ID_UseDitherSlide, value);
            }
        }
    }
}
