using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ParticleTransformData", menuName = "ScriptableObjects/ParticleTransformData")]
public class ParticleTransformData : ScriptableObject
{
    [Serializable]
    public class ParticleInfo
    {
        public string name = "Particle";
        public Vector3 position;
        public Vector3 vector3Rotation;
        public Quaternion rotation;
        public GameObject particlePrefab; // 파티클 시스템을 포함한 프리팹

        // Start() 메서드 제거 (동작하지 않음)
    }

    public List<ParticleInfo> particles = new List<ParticleInfo>();

    // 에디터에서 값이 변경될 때마다 호출됨
    private void OnValidate()
    {
        // 모든 파티클에 대해 rotation 값을 업데이트
        foreach (var particle in particles)
        {
            particle.rotation = Quaternion.Euler(particle.vector3Rotation);
        }
    }
}