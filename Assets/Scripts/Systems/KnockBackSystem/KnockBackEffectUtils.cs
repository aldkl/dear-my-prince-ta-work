using UnityEngine;
using DG.Tweening;
using LogSystem;

public static class KnockBackEffectUtils
{
    public static Sequence ApplyKnockbackEffect(
        Transform target, 
        Rigidbody rb, 
        Vector3 direction, 
        float force, 
        KnockbackType knockbackType,
        float knockbackMultiplier,
        float knockbackDistance,
        float knockbackDuration,
        float bounceHeight,
        Ease knockbackEase)
    {
        Vector3 startPosition = target.position;
        Sequence knockbackSequence = null;
        
        Vector3 modifiedDirection = CalculateKnockbackDirection(direction);
        
        switch (knockbackType)
        {
            case KnockbackType.Physics:
                ApplyPhysicsKnockback(target, rb, modifiedDirection, force, knockbackMultiplier);
                break;
            case KnockbackType.Curve:
                knockbackSequence = ApplyCurveKnockback(target, rb, startPosition, modifiedDirection, force, 
                    knockbackMultiplier, knockbackDistance, knockbackDuration, bounceHeight, knockbackEase);
                break;
        }
        
        return knockbackSequence;
    }

    private static Vector3 CalculateKnockbackDirection(Vector3 collisionDirection)
    {
        float horizontalX = collisionDirection.x;
        
        if (Mathf.Abs(horizontalX) < 0.1f)
        {
            horizontalX = Random.Range(0, 2) * 2 - 1;
            horizontalX *= 0.3f;
        }
        else
        {
            horizontalX = Mathf.Sign(horizontalX) * 0.55f;
        }
        
        Vector3 combinedDirection = new Vector3(horizontalX, 0.45f, 0).normalized;
        
        return combinedDirection;
    }
    
    // 물리 기반 넉백 - 충돌 감지 로직 추가
    private static void ApplyPhysicsKnockback(Transform target, Rigidbody rb, Vector3 direction, float force, float multiplier)
    {
        // 시작 위치 조정 (충돌 방지)
        Vector3 startPosition = target.position;
        Vector3 adjustedStartPosition = AdjustStartPosition(startPosition, direction);
        target.position = adjustedStartPosition;
        
        // 물리 기반 이동 적용
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero; // 기존 속도 초기화
        rb.angularVelocity = Vector3.zero; // 기존 회전 초기화
        rb.AddForce(direction * force * multiplier, ForceMode.Impulse);
        
        // 벽 충돌 감지를 위한 레이캐스트 설정
        int wallLayerMask = LayerMask.GetMask("Bouncerable");
        float colliderRadius = GetColliderRadius(target.GetComponent<Collider>());
        
        // 물리 기반 넉백 후 충돌 감지를 위한 코루틴이나 이벤트를 설정할 수 있음
        // 하지만 물리 기반은 엔진의 충돌 시스템을 사용하므로 별도 구현 필요 없음
    }
    
    // 충돌체 반경 계산
    private static float GetColliderRadius(Collider targetCollider)
    {
        float colliderRadius = 0.5f;
        
        if (targetCollider is CapsuleCollider capsule)
            colliderRadius = capsule.radius;
        else if (targetCollider is SphereCollider sphere)
            colliderRadius = sphere.radius;
        else if (targetCollider is BoxCollider box)
            colliderRadius = Mathf.Min(box.size.x, box.size.z) * 0.5f;
            
        return colliderRadius;
    }
    
    // 베지어 곡선 계산
    private static Vector3 BezierPoint(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        
        Vector3 point = uu * p0;
        point += 2 * u * t * p1;
        point += tt * p2;
        
        return point;
    }
    
    // 시작 위치 조정
    private static Vector3 AdjustStartPosition(Vector3 position, Vector3 direction)
    {
        float offsetDistance = 0.2f;
        Vector3 oppositeDirection = -direction.normalized;
        return position + oppositeDirection * offsetDistance;
    }
    
    // 넉백 경로 계산
    private static void CalculateKnockbackPath(
        Vector3 startPosition, Vector3 direction, float force, float multiplier,
        float distance, float bounceHeight,
        out Vector3 midPoint, out Vector3 targetPosition)
    {
        float knockbackDistance = distance * (force / 10f) * multiplier;
        
        midPoint = new Vector3(
            startPosition.x + direction.x * knockbackDistance * 0.5f,
            startPosition.y + bounceHeight,
            startPosition.z + direction.z * knockbackDistance * 0.5f
        );
        
        targetPosition = startPosition + direction * knockbackDistance;
        targetPosition = new Vector3(targetPosition.x, startPosition.y + bounceHeight * 0.2f, targetPosition.z);
    }
    
    // 벽 충돌 확인
    private static bool CheckWallCollision(
        Vector3 currentPosition, Vector3 targetPosition, 
        float colliderRadius, int wallLayerMask, out Vector3 stopPosition)
    {
        stopPosition = targetPosition;
        Vector3 moveDirection = (targetPosition - currentPosition).normalized;
        float moveDistance = Vector3.Distance(currentPosition, targetPosition);
        
        if (moveDistance <= 0.01f)
            return false;
            
        RaycastHit hit;
        if (Physics.SphereCast(currentPosition, colliderRadius, moveDirection, out hit, moveDistance, wallLayerMask))
        {
            float safeDistance = colliderRadius * 1.1f;
            stopPosition = hit.point - (moveDirection * safeDistance);
            return true;
        }
        
        return false;
    }
    
    // 곡선 넉백 적용 - 벽 충돌 감지 포함
    public static Sequence ApplyCurveKnockback(
        Transform target, Rigidbody rb, Vector3 startPosition, Vector3 direction, 
        float force, float multiplier, float distance, float duration, 
        float bounceHeight, Ease easeType)
    {
        // 리지드바디 설정
        rb.isKinematic = true;
        
        // 시작 위치 조정
        startPosition = AdjustStartPosition(startPosition, direction);
        target.position = startPosition;
        
        // 경로 계산
        Vector3 midPoint, targetPosition;
        CalculateKnockbackPath(startPosition, direction, force, multiplier, distance, bounceHeight, 
                              out midPoint, out targetPosition);
        
        // 충돌 설정
        int wallLayerMask = LayerMask.GetMask("Bouncerable");
        float colliderRadius = GetColliderRadius(target.GetComponent<Collider>());
        
        // 이동 변수
        Vector3 previousPosition = startPosition;
        bool hasCollided = false;
        
        // 시퀀스 생성
        Sequence sequence = DOTween.Sequence();
        
        // 이동 업데이트 로직
        sequence.Append(DOTween.To(() => 0f, value => {
            if (hasCollided) return;
            
            float t = value / 1f;
            Vector3 currentTarget = BezierPoint(startPosition, midPoint, targetPosition, t);
            
            Vector3 stopPosition;
            if (CheckWallCollision(previousPosition, currentTarget, colliderRadius, wallLayerMask, out stopPosition))
            {
                hasCollided = true;
                target.position = stopPosition;
                sequence.Complete();
                return;
            }
            
            target.position = currentTarget;
            previousPosition = currentTarget;
        }, 1f, duration).SetEase(easeType));
        
        // 완료 콜백
        sequence.OnComplete(() => {
            rb.isKinematic = false;
        });
        
        return sequence;
    }
}