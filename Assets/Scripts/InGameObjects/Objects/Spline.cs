using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Splines;

public class Spline : MonoBehaviour
{
    public SplineZoneCollider FrontZone;
    public SplineZoneCollider BackZone;
    public SplineContainer splineContainer; // Spline 대신 SplineContainer 사용
    
    public float duration = 5f; // 전체 경로를 이동하는 데 걸리는 시간
    public bool loop = true; // 반복 여부
    
    private float t = 0f;
    private GameObject playerObject; // 스플라인을 따라 이동할 플레이어 객체
    private bool isMoving = false;
    private Coroutine moveCoroutine;
    private SplineZoneCollider activeZone; // 현재 활성화된 존 참조

    private void Start()
    {
        // 초기화
    }
    
    // 스플라인 이동 시작 메서드
    public void StartSplineMovement(bool isForward)
    {
        // 이미 이동 중이면 중단
        if (isMoving)
        {
            StopSplineMovement();
        }
        
        // 플레이어 찾기
        playerObject = BattleController.Instance.Player.gameObject;
        
        if (playerObject != null && splineContainer != null)
        {
            // 방향에 따라 시작 위치 설정
            t = isForward ? 0f : duration;
            
            // 현재 활성화된 존 저장
            activeZone = isForward ? FrontZone : BackZone;
            
            // 다른 존의 콜라이더도 비활성화
            if (isForward && BackZone != null)
            {
                BackZone.DisableCollider();
            }
            else if (!isForward && FrontZone != null)
            {
                FrontZone.DisableCollider();
            }
            
            // 코루틴 시작
            moveCoroutine = StartCoroutine(MoveAlongSpline(isForward));
            isMoving = true;
            playerObject.GetComponentInChildren<Animator>().SetBool("bIsRun", true);
            playerObject.GetComponent<MovementPhysics>().IsSpline = true;
            Debug.Log("스플라인 이동 시작: " + (isForward ? "정방향" : "역방향"));
        }
    }
    
    // 스플라인 이동 중단 메서드
    public void StopSplineMovement()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }
        
        isMoving = false;
        // Debug.Log("스플라인 이동 중단");
        // playerObject.GetComponentInChildren<Animator>().SetBool("bIsRun", false);
        if(playerObject)
            playerObject.GetComponent<MovementPhysics>().IsSpline = false;
        // 콜라이더 다시 활성화
        EnableAllColliders();
    }
    
    // 스플라인을 따라 이동하는 코루틴
    private IEnumerator MoveAlongSpline(bool isForward)
    {
        float startTime = isForward ? 0f : duration;
        float endTime = isForward ? duration : 0f;
        float currentTime = startTime;
        
        while ((isForward && currentTime < endTime) || (!isForward && currentTime > endTime))
        {
            // 정규화된 시간 계산 (0~1 사이)
            float normalizedTime = currentTime / duration;
            
            // 스플라인 상의 위치 계산
            Vector3 position = splineContainer.EvaluatePosition(normalizedTime);
            playerObject.transform.position = position;
            
            // 스플라인의 방향을 바라보도록 설정
            Vector3 tangent = splineContainer.EvaluateTangent(normalizedTime);
            if (tangent != Vector3.zero)
            {
                // 역방향일 경우 탄젠트 방향 반전
                if (!isForward) tangent = -tangent;
                playerObject.transform.forward = tangent;
            }
            
            // 시간 업데이트
            currentTime += (isForward ? Time.deltaTime : -Time.deltaTime);
            
            yield return null;
        }
        
        // 이동 완료
        float finalNormalizedTime = endTime / duration;
        Vector3 finalPosition = splineContainer.EvaluatePosition(finalNormalizedTime);
        playerObject.transform.position = finalPosition;

        if (playerObject.GetComponent<GroundDetector>().IsGrounded)
        {
            playerObject.GetComponent<MovementPhysics>().IsSpline = false;
        }
        playerObject.GetComponentInChildren<Animator>().SetBool("bIsRun", false);
        // 이동이 끝났으므로 콜라이더 다시 활성화
        EnableAllColliders();
        
        
        
        isMoving = false;
    }
    
    // 모든 콜라이더 활성화
    private void EnableAllColliders()
    {
        if (FrontZone != null)
        {
            FrontZone.EnableCollider();
        }
        
        if (BackZone != null)
        {
            BackZone.EnableCollider();
        }
    }
    
    private void OnDisable()
    {
        // 컴포넌트가 비활성화될 때 이동 중단
        StopSplineMovement();
    }
}