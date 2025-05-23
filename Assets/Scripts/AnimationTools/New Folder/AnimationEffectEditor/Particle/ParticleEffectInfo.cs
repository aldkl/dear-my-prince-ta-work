// ParticleEffectInfo.cs에 스케일 정보 추가

using UnityEngine;

public class ParticleEffectInfo
{
    public string PrefabPath;
    public float NormalizedTime;
    public Vector3 LocalPosition;
    public Quaternion LocalRotation;
    public Vector3 LocalScale = Vector3.one;
    public float Delay;
    public bool IsWorldSpace;
    public Transform Parent;
    public string ParentName;
    public GameObject ParticleInstance;
    public bool Loop = true;
    public bool hasPlayed = false;
    public float lastTimeSeen = -1f;
}