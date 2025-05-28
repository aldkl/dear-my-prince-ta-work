using System;
using System.Collections;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Splines;

public class Spline : MonoBehaviour
{
    public SplineZoneCollider FrontZone;
    public SplineZoneCollider BackZone;
    public SplineContainer splineContainer;
    
    public float duration = 5f; // 전체 경로를 이동하는 데 걸리는 시간
    public bool loop = true; // 반복 여부
    
    [Header("Map Section Control")]
    [SerializeField] private int sectionIndexOffset = 1; // Front: +1, Back: -1로 작동할 오프셋
    
    private float t = 0f;
    private GameObject playerObject; // 스플라인을 따라 이동할 플레이어 객체
    private bool isMoving = false;
    private Coroutine moveCoroutine;
    private SplineZoneCollider activeZone; // 현재 활성화된 존 참조
    private MapManager mapManager; // 직접 참조용 변수

    private void Start()
    {
        GetPlayerAsync().Forget();
    }

    private async UniTask GetPlayerAsync()
    {
        var player = await BattleController.Instance.GetPlayer();
        playerObject = player.gameObject;
    }

    // MapManager 참조 가져오기
    private MapManager GetMapManager()
    {
        if (mapManager == null)
        {
            mapManager = MapManager.Instance;
        }
        return mapManager;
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
        
        if (playerObject != null && splineContainer != null)
        {
            // 방향에 따라 시작 위치 설정
            t = isForward ? 0f : duration;
            
            // 현재 활성화된 존 저장
            activeZone = isForward ? FrontZone : BackZone;
            
            // 맵 매니저 참조 가져오기
            MapManager mapManager = GetMapManager();
            
            // 방향에 따라 맵 섹션 인덱스 이동 (Front: +1, Back: -1)
            if (isForward)
            {
                // Front 방향으로 이동 시 섹션 인덱스 증가
                mapManager.MoveToNextSection(sectionIndexOffset);
                
                // Back 존 콜라이더 비활성화
                if (BackZone != null)
                {
                    BackZone.DisableCollider();
                }
            }
            else
            {
                // Back 방향으로 이동 시 섹션 인덱스 감소
                mapManager.MoveToNextSection(-sectionIndexOffset);
                mapManager.UpdateVisibleSections();
                // Front 존 콜라이더 비활성화
                if (FrontZone != null)
                {
                    FrontZone.DisableCollider();
                }
            }
            
            CameraManager.Instance.ApplySettings(CameraManager.Instance.zsplineSetting);
            // 코루틴 시작
            moveCoroutine = StartCoroutine(MoveAlongSpline(isForward));
            isMoving = true;
            var animator = playerObject.GetComponentInChildren<Animator>();
            AnimationUtil.SetBool(animator, ParamHash.BIsRun, true);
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
        
        if(playerObject)
        {
            playerObject.GetComponent<MovementPhysics>().IsSpline = false;
            var animator = playerObject.GetComponentInChildren<Animator>();
            AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        }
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

        // 이동이 완료된 후에 플레이어 상태 업데이트
        if (playerObject.GetComponent<GroundDetector>().IsGrounded)
        {
            playerObject.GetComponent<MovementPhysics>().IsSpline = false;
        }
        
        var animator = playerObject.GetComponentInChildren<Animator>();
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        
        // 이동이 끝났으므로 콜라이더 다시 활성화
        EnableAllColliders();
        mapManager.UpdateVisibleSections();
        isMoving = false;
        
        CameraManager.Instance.ApplySettings(CameraManager.Instance.GetPreviousSetting());
        
        ///Debug.Log("스플라인 이동 완료");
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
        // 컴포넌트가 비활성화될 때만 이동 중단
        if (isMoving)
        {
            StopSplineMovement();
        }
    }
}