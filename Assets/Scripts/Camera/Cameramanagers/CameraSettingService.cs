using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using Unity.Cinemachine;

/// <summary>
/// 카메라 Composer 파라미터 전환/조회 전담
/// </summary>
public sealed class CameraSettingsService
{
    private readonly CinemachinePositionComposer composer;
    private readonly CameraSettings defaultSettings;

    private CameraSettings previousSettings;
    private CameraSettings currentSettings;

    private readonly List<Tweener> tweeners = new();

    public CameraSettingsService(CinemachinePositionComposer composer, CameraSettings defaultSettings)
    {
        this.composer = composer;
        this.defaultSettings = defaultSettings;
    }

    public void ApplySettings(CameraSettings settings, float duration = -1)
    {
        if (settings == null || composer == null) return;

        float actualDuration = duration >= 0
            ? duration
            : (settings.transitionSettings.useTransitionSettings ? settings.transitionSettings.duration : 0.5f);

        StopAllTweens();
        previousSettings = currentSettings;
        currentSettings  = settings;

        var s = settings.composerSettings;

        if (actualDuration <= 0) ApplyImmediate(s);
        else
        {
            var curve = settings.transitionSettings.useTransitionSettings
                ? settings.transitionSettings.transitionCurve
                : AnimationCurve.EaseInOut(0,0,1,1);
            ApplySmooth(s, actualDuration, curve);
        }
    }

    // ------- 개별 파라미터(툴함수) -------
    public void SetDeadZone(float width, float height, float duration = -1, AnimationCurve curve = null)
    {
        if (composer == null) return;
        float d = duration >= 0 ? duration : (defaultSettings ? defaultSettings.transitionSettings.duration : 0.5f);
        var c = curve ?? (defaultSettings ? defaultSettings.transitionSettings.transitionCurve : null);

        StopTweensAffecting("DeadZone");
        if (d <= 0)
        {
            composer.Composition.DeadZone.Enabled = true;
            composer.Composition.DeadZone.Size = new Vector2(width, height);
        }
        else
        {
            Vector2 cur = composer.Composition.DeadZone.Size;
            tweeners.Add(DOTween.To(()=>cur.x,  x => {
                var dz = composer.Composition.DeadZone;
                dz.Enabled = true; dz.Size = new Vector2(x, dz.Size.y);
            }, width, d).SetEase(c));
            tweeners.Add(DOTween.To(()=>cur.y,  y => {
                var dz = composer.Composition.DeadZone;
                dz.Enabled = true; dz.Size = new Vector2(dz.Size.x, y);
            }, height, d).SetEase(c));
        }
    }

    public void SetSoftZone(float width, float height, float duration = -1, AnimationCurve curve = null)
    {
        if (composer == null) return;
        float d = duration >= 0 ? duration : (defaultSettings ? defaultSettings.transitionSettings.duration : 0.5f);
        var c = curve ?? (defaultSettings ? defaultSettings.transitionSettings.transitionCurve : null);

        StopTweensAffecting("SoftZone");
        if (d <= 0)
        {
            composer.Composition.HardLimits.Enabled = true;
            composer.Composition.HardLimits.Size = new Vector2(width, height);
        }
        else
        {
            Vector2 cur = composer.Composition.HardLimits.Size;
            tweeners.Add(DOTween.To(()=>cur.x,  x => {
                var hl = composer.Composition.HardLimits;
                hl.Enabled = true; hl.Size = new Vector2(x, hl.Size.y);
            }, width, d).SetEase(c));
            tweeners.Add(DOTween.To(()=>cur.y,  y => {
                var hl = composer.Composition.HardLimits;
                hl.Enabled = true; hl.Size = new Vector2(hl.Size.x, y);
            }, height, d).SetEase(c));
        }
    }

    public void SetBias(float biasX, float biasY, float duration = -1, AnimationCurve curve = null)
    {
        if (composer == null) return;
        float d = duration >= 0 ? duration : (defaultSettings ? defaultSettings.transitionSettings.duration : 0.5f);
        var c = curve ?? (defaultSettings ? defaultSettings.transitionSettings.transitionCurve : null);

        StopTweensAffecting("Bias");
        if (d <= 0)
        {
            composer.Composition.ScreenPosition = new Vector2(biasX, biasY);
        }
        else
        {
            Vector2 cur = composer.Composition.ScreenPosition;
            tweeners.Add(DOTween.To(()=>cur.x, x => {
                composer.Composition.ScreenPosition = new Vector2(x, composer.Composition.ScreenPosition.y);
            }, biasX, d).SetEase(c));
            tweeners.Add(DOTween.To(()=>cur.y, y => {
                composer.Composition.ScreenPosition = new Vector2(composer.Composition.ScreenPosition.x, y);
            }, biasY, d).SetEase(c));
        }
    }

    public CameraSettings GetPrevious() => previousSettings;
    public CameraSettings GetCurrent()  => currentSettings ?? BuildFromComposer();

    // ------- 내부 구현 -------
    private void ApplyImmediate(CameraSettings.PositionComposerSettings s)
    {
        if (s.useCameraDistance) composer.CameraDistance = s.cameraDistance;
        if (s.useHerdLimits)
        {
            composer.Composition.HardLimits.Enabled = true;
            composer.Composition.HardLimits.Size = s.herdLimitsSize;
            composer.Composition.HardLimits.Offset = s.herdLimitsOffset;
        }
        if (s.useDeadZone)
        {
            composer.Composition.DeadZone.Enabled = true;
            composer.Composition.DeadZone.Size = s.deadZoneSize;
        }
        if (s.useScreenPosition) composer.Composition.ScreenPosition = s.screenPosition;
        if (s.useTargetOffset)   composer.TargetOffset               = s.targetOffset;
        if (s.useCenterOnActivate) composer.CenterOnActivate         = s.centerOnActivate;
    }

    private void ApplySmooth(CameraSettings.PositionComposerSettings s, float dur, AnimationCurve curve)
    {
        if (s.useCameraDistance)
            tweeners.Add(DOTween.To(()=>composer.CameraDistance, v=>composer.CameraDistance=v, s.cameraDistance, dur).SetEase(curve));
        if (s.useDeadZone)
            tweeners.Add(DOTween.To(()=>composer.Composition.DeadZone.Size, v=>composer.Composition.DeadZone.Size=v, s.deadZoneSize, dur).SetEase(curve));
        if (s.useScreenPosition)
            tweeners.Add(DOTween.To(()=>composer.Composition.ScreenPosition, v=>composer.Composition.ScreenPosition=v, s.screenPosition, dur).SetEase(curve));
        if (s.useHerdLimits)
            tweeners.Add(DOTween.To(()=>composer.Composition.HardLimits.Size, v=>composer.Composition.HardLimits.Size=v, s.herdLimitsSize, dur).SetEase(curve));
        if (s.useTargetOffset)
            tweeners.Add(DOTween.To(()=>composer.TargetOffset, v=>composer.TargetOffset=v, s.targetOffset, dur).SetEase(curve));
        if (s.useCenterOnActivate) composer.CenterOnActivate = s.centerOnActivate;
    }

    private CameraSettings BuildFromComposer()
    {
        if (!composer) return null;

        var cur = ScriptableObject.CreateInstance<CameraSettings>();
        cur.composerSettings.useCameraDistance = true;
        cur.composerSettings.cameraDistance    = composer.CameraDistance;
        cur.composerSettings.useScreenPosition = true;
        cur.composerSettings.screenPosition    = composer.Composition.ScreenPosition;
        cur.composerSettings.useDeadZone       = true;
        cur.composerSettings.deadZoneSize      = composer.Composition.DeadZone.Size;
        cur.composerSettings.useHerdLimits     = true;
        cur.composerSettings.herdLimitsSize    = composer.Composition.HardLimits.Size;
        cur.composerSettings.herdLimitsOffset  = composer.Composition.HardLimits.Offset;
        cur.composerSettings.useTargetOffset   = true;
        cur.composerSettings.targetOffset      = composer.TargetOffset;
        cur.composerSettings.useCenterOnActivate = true;
        cur.composerSettings.centerOnActivate    = composer.CenterOnActivate;

        if (defaultSettings)
        {
            cur.transitionSettings.useTransitionSettings = true;
            cur.transitionSettings.transitionCurve       = defaultSettings.transitionSettings.transitionCurve;
            cur.transitionSettings.duration              = defaultSettings.transitionSettings.duration;

            cur.useTargetSettings = true;
            cur.targetCurve         = defaultSettings.targetCurve;
            cur.defaultTargetWeight = defaultSettings.defaultTargetWeight;
            cur.defaultTargetRadius = defaultSettings.defaultTargetRadius;
        }
        return cur;
    }

    public void StopAllTweens()
    {
        foreach (var t in tweeners) t.Kill();
        tweeners.Clear();
    }

    private void StopTweensAffecting(string key)
    {
        foreach (var t in tweeners.ToArray())
        {
            if (t.ToString().Contains(key))
            {
                t.Kill();
                tweeners.Remove(t);
            }
        }
    }
}
