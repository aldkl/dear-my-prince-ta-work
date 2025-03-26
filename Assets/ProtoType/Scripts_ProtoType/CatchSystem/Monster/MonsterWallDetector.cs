using System;
using UnityEngine;

public class MonsterWallDetector : MonoBehaviour
{
    private CatchMonsterSO parameters;
    private float wallDetectionDistance = 0.1f;
    private float wallSlideSmoothing = 0.5f;
    private float dragReleaseThreshold = 0.5f;
    
    private static readonly Vector3[] Directions = new Vector3[] 
    { 
        Vector3.right, Vector3.left, Vector3.up, Vector3.down,
        new Vector3(1, 1, 0).normalized, new Vector3(1, -1, 0).normalized,
        new Vector3(-1, 1, 0).normalized, new Vector3(-1, -1, 0).normalized
    };
    private LayerMask ignoredLayers;
    
    public Action<Vector3> OnWallCollision;
    public Action OnWallSlide;
    
    private Vector3? wallNormal;
    private Vector3? previousWallNormal;
    private Vector3 smoothedWallNormal;
    private bool isAgainstWall = false;
    
    public void SetSO(CatchMonsterSO newParameters)
    {
        parameters = newParameters;
    }
    
    public void SetIgnoredLayers(LayerMask layers)
    {
        ignoredLayers = layers;
    }
    
    public LayerMask GetIgnoredLayers() => ignoredLayers;
    public bool IsAgainstWall() => isAgainstWall;
    public Vector3? GetWallNormal() => wallNormal;
    
    public void Reset()
    {
        isAgainstWall = false;
        wallNormal = null;
        previousWallNormal = null;
    }
    
    public void DetectWalls()
    {
        isAgainstWall = false;
        wallNormal = null;
        
        foreach (Vector3 dir in Directions)
        {
            RaycastHit hit;
            // 모든 레이어를 포함한 마스크
            LayerMask allLayersMask = ~0;
            // 무시할 레이어를 제외한 마스크  
            LayerMask raycastMask = allLayersMask & ~ignoredLayers;
            
            if (Physics.Raycast(transform.position, dir, out hit, wallDetectionDistance, raycastMask))
            {
                if (!hit.collider.isTrigger && hit.collider.gameObject.layer != gameObject.layer)
                {
                    isAgainstWall = true;
                    wallNormal = hit.normal;
                    OnWallCollision?.Invoke(hit.normal);
                    break;
                }
            }
        }
        
        if (isAgainstWall && wallNormal.HasValue)
        {
            PreventWallNormalDramaticChange(wallNormal.Value);
        }
        else
        {
            previousWallNormal = null;
        }
    }

    private void PreventWallNormalDramaticChange(Vector3 normal)
    {
        // 벽 법선의 급격한 변화를 방지하기 위한 평활화
        if (previousWallNormal.HasValue)
        {
            smoothedWallNormal = Vector3.Lerp(previousWallNormal.Value, normal, wallSlideSmoothing);
            wallNormal = smoothedWallNormal;
        }

        previousWallNormal = wallNormal;
    }

    public void SetWallCollision(Vector3 normal)
    {
        isAgainstWall = true;
        wallNormal = normal;
        PreventWallNormalDramaticChange(normal);
    }
    
    public bool CheckDragReleaseCondition(Vector3 mouseDirection)
    {
        if (!isAgainstWall || !wallNormal.HasValue) return false;
        
        // 벽 법선과 마우스 이동 방향 사이의 각도 계산
        float angle = Vector3.Angle(mouseDirection, wallNormal.Value);
        
        // 각도가 작으면 (비슷한 방향이면) 반대 방향으로 움직이는 것
        if (angle < 45f)
        {
            // 마우스 이동량이 임계값을 넘으면 드래그 해제
            float oppositeMagnitude = Vector3.Dot(mouseDirection, wallNormal.Value) * mouseDirection.magnitude;
            return oppositeMagnitude > parameters.DragReleaseThreshold;;
        }
        
        return false;
    }
}