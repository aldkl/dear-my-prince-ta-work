using UnityEngine;
using DG.Tweening;

public class FogLightController : MonoBehaviour
{
    [SerializeField] private FogLightSettingsSO settings;

    private Tween currentTween;
    private Light directionalLight;

    [System.Serializable]
    private class FogLightSnapshot
    {
        public bool fogEnabled;
        public float fogStartDistance;
        public float fogEndDistance;
        public Color fogColor;

        public bool hasLight;
        public Color lightColor;
        public float lightIntensity;
        public Texture lightCookie; // 여전히 Texture로 둬도 됨
    }

    private FogLightSnapshot previousSettings;
    private bool hasPreviousSettings = false;

    private void Awake()
    {
        GameObject lightObj = GameObject.FindGameObjectWithTag("DirectionalLight");
        if (lightObj != null)
        {
            directionalLight = lightObj.GetComponent<Light>();
            if (directionalLight != null && directionalLight.type != LightType.Directional)
                directionalLight = null; // 안전장치
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ApplyTarget();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            RestoreOriginal();
        }
    }

    // 현재 상태 저장
    private FogLightSnapshot CaptureCurrentSettings()
    {
        FogLightSnapshot snap = new FogLightSnapshot();

        snap.fogEnabled = RenderSettings.fog;
        snap.fogStartDistance = RenderSettings.fogStartDistance;
        snap.fogEndDistance = RenderSettings.fogEndDistance;
        snap.fogColor = RenderSettings.fogColor;

        if (directionalLight != null)
        {
            snap.hasLight = true;
            snap.lightColor = directionalLight.color;
            snap.lightIntensity = directionalLight.intensity;
            snap.lightCookie = directionalLight.cookie;
        }
        else
        {
            snap.hasLight = false;
        }

        return snap;
    }

    private void ApplyTarget()
    {
        KillCurrentTween();

        previousSettings = CaptureCurrentSettings();
        hasPreviousSettings = true;

        if (settings.enableFogOnTrigger)
            RenderSettings.fog = true;

        var seq = DOTween.Sequence();

        // Fog
        seq.Join(DOTween.To(() => RenderSettings.fogStartDistance,
                            x => RenderSettings.fogStartDistance = x,
                            settings.fogStartDistance, settings.transitionDuration)
                        .SetEase(settings.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.fogEndDistance,
                            x => RenderSettings.fogEndDistance = x,
                            settings.fogEndDistance, settings.transitionDuration)
                        .SetEase(settings.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.fogColor,
                            x => RenderSettings.fogColor = x,
                            settings.fogColor, settings.transitionDuration)
                        .SetEase(settings.transitionCurve));

        // Light
        if (directionalLight != null)
        {
            seq.Join(directionalLight.DOIntensity(settings.lightIntensity, settings.transitionDuration)
                                     .SetEase(settings.transitionCurve));

            seq.Join(directionalLight.DOColor(settings.lightColor, settings.transitionDuration)
                                     .SetEase(settings.transitionCurve));
            seq.OnComplete(() =>
            {
                directionalLight.cookie = settings.cookie;
            });

        }
        currentTween = seq;
    }

    private void RestoreOriginal()
    {
        KillCurrentTween();

        if (!hasPreviousSettings)
        {
            RenderSettings.fog = false;
            return;
        }

        var seq = DOTween.Sequence();

        // Fog
        seq.Join(DOTween.To(() => RenderSettings.fogStartDistance,
                            x => RenderSettings.fogStartDistance = x,
                            previousSettings.fogStartDistance, settings.transitionDuration)
                        .SetEase(settings.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.fogEndDistance,
                            x => RenderSettings.fogEndDistance = x,
                            previousSettings.fogEndDistance, settings.transitionDuration)
                        .SetEase(settings.transitionCurve));

        seq.Join(DOTween.To(() => RenderSettings.fogColor,
                            x => RenderSettings.fogColor = x,
                            previousSettings.fogColor, settings.transitionDuration)
                        .SetEase(settings.transitionCurve));

        // Light
        if (previousSettings.hasLight && directionalLight != null)
        {
            seq.Join(directionalLight.DOIntensity(previousSettings.lightIntensity, settings.transitionDuration)
                                     .SetEase(settings.transitionCurve));

            seq.Join(directionalLight.DOColor(previousSettings.lightColor, settings.transitionDuration)
                                     .SetEase(settings.transitionCurve));
        }

        seq.OnComplete(() =>
        {
            RenderSettings.fog = previousSettings.fogEnabled;
            directionalLight.cookie = previousSettings.lightCookie;
        });

        currentTween = seq;
    }

    private void KillCurrentTween()
    {
        if (currentTween != null && currentTween.IsActive())
        {
            currentTween.Kill();
            currentTween = null;
        }
    }
}
