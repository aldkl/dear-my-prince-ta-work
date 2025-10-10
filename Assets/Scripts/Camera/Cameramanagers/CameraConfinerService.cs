using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Confiner 박스 전환 로직(우선순위/부피/히스테리시스) 담당
/// </summary>
public sealed class CameraConfinerService
{
    private readonly MonoBehaviour owner;
    private readonly CinemachineConfiner3D confiner;
    private readonly bool preferSmallerVolume;
    private readonly float rebindDelayOneFrame;
    private readonly float hysteresisDelay;

    private readonly List<CameraConfinersBox> activeBoxes = new();
    private CameraConfinersBox currentBox;
    private Coroutine switchCo;

    public CameraConfinerService(MonoBehaviour owner,
                                 CinemachineConfiner3D confiner,
                                 bool preferSmallerVolume,
                                 float rebindDelayOneFrame,
                                 float hysteresisDelay)
    {
        this.owner = owner;
        this.confiner = confiner;
        this.preferSmallerVolume = preferSmallerVolume;
        this.rebindDelayOneFrame = rebindDelayOneFrame;
        this.hysteresisDelay     = hysteresisDelay;
    }

    public void NotifyEnter(CameraConfinersBox box)
    {
        if (!box) return;
        if (!activeBoxes.Contains(box)) activeBoxes.Add(box);
        RequestSwitch(PickBest());
    }

    public void NotifyExit(CameraConfinersBox box)
    {
        if (!box) return;
        activeBoxes.Remove(box);
        RequestSwitch(PickBest());
    }

    public void SetConfiner(BoxCollider box)
    {
        if (!confiner || confiner.BoundingVolume == box) return;
        owner.StartCoroutine(SwapConfiner(box));
    }

    private IEnumerator SwapConfiner(BoxCollider newVolume)
    {
        confiner.enabled = false;
        confiner.BoundingVolume = null;
        if (rebindDelayOneFrame > 0f) yield return null;
        confiner.BoundingVolume = newVolume;
        confiner.enabled = true;
    }

    private void RequestSwitch(CameraConfinersBox next)
    {
        if (switchCo != null) { owner.StopCoroutine(switchCo); switchCo = null; }
        if (!next || next == currentBox) return;
        switchCo = owner.StartCoroutine(DelayedSwitch(next));
    }

    private IEnumerator DelayedSwitch(CameraConfinersBox box)
    {
        yield return new WaitForSeconds(hysteresisDelay);
        if (box.IsPlayerInside)
        {
            currentBox = box;
            SetConfiner(box.ChildCollider);
        }
        switchCo = null;
    }

    private CameraConfinersBox PickBest()
    {
        if (activeBoxes.Count == 0) return null;

        var cand = activeBoxes.OrderByDescending(b => b.Priority).ToList();
        if (cand.Count == 1) return cand[0];

        if (preferSmallerVolume)
        {
            return cand.OrderBy(b => {
                var c = b.ChildCollider;
                var s = Vector3.Scale(c.size, c.transform.lossyScale);
                return s.x*s.y*s.z;
            }).First();
        }
        return cand.First();
    }
}
