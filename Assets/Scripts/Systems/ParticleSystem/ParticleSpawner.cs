using UnityEngine;

public class ParticleSpawner : MonoBehaviour
{
    public ParticleTransformData particleData;
    public Transform targetTransform; // 기준이 될 타겟 트랜스폼
    private Transform defaultTransform; // 타겟이 없을 경우 사용할 기본 트랜스폼
    
    void Awake()
    {
        // 타겟이 없을 경우 사용할 기본 트랜스폼 생성
        if (targetTransform == null)
        {
            GameObject defaultObj = new GameObject("DefaultParticleOrigin");
            defaultObj.transform.position = Vector3.zero;
            defaultObj.transform.rotation = Quaternion.identity;
            defaultTransform = defaultObj.transform;
            
            // 이 스크립트가 파괴될 때 함께 파괴되도록 설정
            defaultObj.transform.SetParent(transform);
        }
    }
    
    void Start()
    {
        SpawnParticles();
    }
    
    public void SpawnParticles()
    {
        if (particleData == null) return;
        
        // 실제 사용할 트랜스폼 결정 (타겟이 있으면 타겟, 없으면 기본 트랜스폼)
        Transform referenceTransform = targetTransform != null ? targetTransform : defaultTransform;
        
        if (referenceTransform == null)
        {
            Debug.LogWarning("No target transform specified and default transform is not available.");
            return;
        }
        
        foreach (var particleInfo in particleData.particles)
        {
            if (particleInfo.particlePrefab != null)
            {
                // 타겟 트랜스폼을 기준으로 로컬 위치와 회전 계산
                Vector3 worldPosition = referenceTransform.TransformPoint(particleInfo.position);
                Quaternion worldRotation = referenceTransform.rotation * particleInfo.rotation;
                
                // 계산된 월드 위치와 회전으로 파티클 생성
                GameObject newParticle = Instantiate(
                    particleInfo.particlePrefab,
                    worldPosition,
                    worldRotation
                );
                
                newParticle.name = particleInfo.name;
            }
        }
    }
    
    // 런타임에 타겟을 변경하고 파티클을 다시 생성하는 메서드
    public void SetTargetAndRespawn(Transform newTarget)
    {
        targetTransform = newTarget;
        
        // 기존 파티클 제거 (필요시 구현)
        // ClearExistingParticles();
        
        // 새 타겟 기준으로 파티클 생성
        SpawnParticles();
    }
    
    // 기존에 생성된 파티클을 제거하는 메서드 (필요시 사용)
    public void ClearExistingParticles()
    {
        // 태그나 이름 등으로 생성된 파티클을 찾아서 제거하는 로직
        GameObject[] existingParticles = GameObject.FindGameObjectsWithTag("SpawnedParticle");
        foreach (var particle in existingParticles)
        {
            Destroy(particle);
        }
    }
    
    private void OnDestroy()
    {
        // 기본 트랜스폼이 자식으로 설정되어 있지 않은 경우에만 직접 제거
        if (defaultTransform != null && defaultTransform.parent != transform)
        {
            Destroy(defaultTransform.gameObject);
        }
    }
}
