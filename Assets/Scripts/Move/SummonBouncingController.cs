// using UnityEngine;
// using System;
// using UnityEditor;
//
// /// <summary>
// /// 정령의 핑퐁 바운싱 움직임을 제어하는 컨트롤러 - 화면 기준 바운싱 수정 버전
// /// </summary>
// public class SummonBouncingController : MonoBehaviour
// {
//     private Camera mainCamera;
//     private Transform target;
//     private LayerMask collisionLayers;
//     
//     [Header("바운싱 설정")]
//     [SerializeField] private float bounceSpeed = 5.0f; // 초당 화면 너비의 비율 (1.0 = 화면 너비를 1초에 이동)
//     [SerializeField] private float bounceDuration = 5.0f;
//     [SerializeField] private float bounceCooldown = 0.1f;
//     [SerializeField] private float edgeBounceBuffer = 20.0f;
//     
//     [Header("바운스 효과")]
//     [SerializeField] private float groundBounceMultiplier = 1.5f;
//     [SerializeField] private float minDiagonalComponent = 0.3f;
//     
//     [Header("멈춤 감지")]
//     [SerializeField] private float stuckDetectionTime = 0.4f;
//     [SerializeField] private float minMovementThreshold = 0.05f;
//     
//     // 위치 및 방향 변수
//     private Vector2 screenPosition;
//     private Vector2 previousScreenPosition;
//     private Vector2 screenDirection;
//     
//     // 상태 변수
//     private bool isActive = false;
//     private float timer = 0f;
//     private float lastBounceTime = 0f;
//     
//     // 멈춤 감지 관련 변수
//     private Vector2 lastScreenPosition;
//     private float stuckTimer = 0f;
//     
//     // Z축 고정 관련 변수
//     private float fixedZValue;
//     
//     // 이벤트
//     public Action OnBounceComplete;
//     
//     /// <summary>
//     /// 초기화 메서드
//     /// </summary>
//     public void Initialize(Transform targetTransform, LayerMask layers, float duration = -1)
//     {
//         target = targetTransform;
//         mainCamera = Camera.main;
//         collisionLayers = layers;
//         
//         if (duration > 0)
//         {
//             bounceDuration = duration;
//         }
//         
//         // 타겟과 동일한 Z축 값 사용
//         fixedZValue = target.position.z;
//         
//         isActive = false;
//         
//         Debug.Log("바운싱 컨트롤러 초기화 완료. 타겟: " + targetTransform.name);
//     }
//     
//     /// <summary>
//     /// 바운싱 시작
//     /// </summary>
//     public void StartBouncing(Vector2 initialScreenDirection, float duration = -1)
//     {
//         // 제공된 경우 지속 시간 설정
//         if (duration > 0)
//         {
//             bounceDuration = duration;
//         }
//         
//         // 현재 위치를 스크린 좌표로 변환
//         screenPosition = mainCamera.WorldToScreenPoint(transform.position);
//         previousScreenPosition = screenPosition;
//         lastScreenPosition = screenPosition;
//         
//         // 초기 방향 정규화
//         screenDirection = initialScreenDirection.normalized;
//         
//         // 대각선 방향 보장
//         EnsureDiagonalDirection();
//         
//         // 화면 중앙을 향하지 않도록 방향 조정
//         AdjustDirectionAwayFromCenter();
//         
//         // 변수 초기화
//         timer = 0f;
//         lastBounceTime = 0f;
//         stuckTimer = 0f;
//         
//         // 활성화
//         isActive = true;
//         
//         Debug.Log("핑퐁 모드 시작! 스크린 방향: " + screenDirection + 
//                   ", 지속 시간: " + bounceDuration + "초");
//     }
//     
//     /// <summary>
//     /// 월드 방향을 입력받아 바운싱 시작 (호환성 유지)
//     /// </summary>
//     public void StartBouncing(Vector3 initialWorldDirection, float duration = -1)
//     {
//         // 월드 방향을 스크린 방향으로 변환
//         Vector2 screenDir = ConvertWorldDirectionToScreenDirection(initialWorldDirection);
//         
//         // 변환된 스크린 방향으로 바운싱 시작
//         StartBouncing(screenDir, duration);
//     }
//     
//     /// <summary>
//     /// 바운싱 중지
//     /// </summary>
//     public void StopBouncing()
//     {
//         if (isActive)
//         {
//             isActive = false;
//             OnBounceComplete?.Invoke();
//             Debug.Log("핑퐁 모드 종료");
//         }
//     }
//     
//     /// <summary>
//     /// 바운싱 상태 확인
//     /// </summary>
//     public bool IsActive()
//     {
//         return isActive;
//     }
//     
//     /// <summary>
//     /// 남은 바운싱 시간 반환
//     /// </summary>
//     public float GetRemainingTime()
//     {
//         if (!isActive) return 0f;
//         return Mathf.Max(0f, bounceDuration - timer);
//     }
//     
//     private void Update()
//     {
//         if (!isActive) return;
//         
//         // 타이머 업데이트
//         timer += Time.deltaTime;
//         if (timer >= bounceDuration)
//         {
//             StopBouncing();
//             return;
//         }
//     }
//     
//     private void FixedUpdate()
//     {
//         if (!isActive) return;
//         
//         // 이전 위치 저장
//         previousScreenPosition = screenPosition;
//         
//         // 스크린 위치 업데이트 (화면 너비 기준 비율로 계산)
//         float screenWidthBasedSpeed = Screen.width * bounceSpeed * Time.fixedDeltaTime;
//         screenPosition += screenDirection * screenWidthBasedSpeed;
//         
//         // 화면 경계 충돌 검사
//         CheckScreenBounds();
//         
//         // 월드 오브젝트 충돌 검사 (레이캐스트 활용)
//         CheckWorldCollisions();
//         
//         // 멈춤 상태 확인
//         CheckIfStuck();
//         
//         // 스크린 좌표를 월드 좌표로 변환 (Z축 고정 유지)
//         Vector3 newWorldPosition = ScreenToWorldPointWithFixedZ(screenPosition);
//         transform.position = newWorldPosition;
//         
//         // 추가 바닥 검사
//         EnsureAboveGround();
//     }
//     
//     /// <summary>
//     /// 화면 경계 충돌 검사 및 처리
//     /// </summary>
//     private void CheckScreenBounds()
//     {
//         bool bounced = false;
//         
//         // 왼쪽/오른쪽 경계 충돌
//         if (screenPosition.x < edgeBounceBuffer)
//         {
//             screenDirection.x = Mathf.Abs(screenDirection.x);
//             screenPosition.x = edgeBounceBuffer;
//             bounced = true;
//             Debug.Log("왼쪽 화면 경계에 충돌");
//         }
//         else if (screenPosition.x > Screen.width - edgeBounceBuffer)
//         {
//             screenDirection.x = -Mathf.Abs(screenDirection.x);
//             screenPosition.x = Screen.width - edgeBounceBuffer;
//             bounced = true;
//             Debug.Log("오른쪽 화면 경계에 충돌");
//         }
//         
//         // 위/아래 경계 충돌
//         if (screenPosition.y < edgeBounceBuffer)
//         {
//             screenDirection.y = Mathf.Abs(screenDirection.y);
//             screenPosition.y = edgeBounceBuffer;
//             bounced = true;
//             Debug.Log("아래쪽 화면 경계에 충돌");
//         }
//         else if (screenPosition.y > Screen.height - edgeBounceBuffer)
//         {
//             screenDirection.y = -Mathf.Abs(screenDirection.y);
//             screenPosition.y = Screen.height - edgeBounceBuffer;
//             bounced = true;
//             Debug.Log("위쪽 화면 경계에 충돌");
//         }
//         
//         // 충돌 발생 시 처리
//         if (bounced && Time.time - lastBounceTime > bounceCooldown)
//         {
//             // 대각선 방향 보장
//             EnsureDiagonalDirection();
//             lastBounceTime = Time.time;
//         }
//     }
//     
//     /// <summary>
//     /// 월드 오브젝트와의 충돌 검사 및 처리
//     /// </summary>
//     private void CheckWorldCollisions()
//     {
//         // 쿨다운 확인
//         if (Time.time - lastBounceTime < bounceCooldown) return;
//         
//         // 이전 프레임과 현재 프레임 위치
//         Vector3 prevWorldPos = ScreenToWorldPointWithFixedZ(previousScreenPosition);
//         Vector3 currWorldPos = ScreenToWorldPointWithFixedZ(screenPosition);
//         
//         // 이동 방향 및 거리 계산
//         Vector3 moveDirection = currWorldPos - prevWorldPos;
//         float distance = moveDirection.magnitude;
//         
//         if (distance <= 0.001f) return;
//         
//         // 레이캐스트 수행 (충돌 레이어 사용)
//         RaycastHit hit;
//         if (Physics.Raycast(prevWorldPos, moveDirection.normalized, out hit, distance, collisionLayers))
//         {
//             // 충돌 표면 법선 벡터 (XY 평면 내로 정규화)
//             Vector3 normal = hit.normal;
//             normal.z = 0; // Z 성분 제거
//             normal.Normalize();
//             
//             // 월드 공간의 이동 방향
//             Vector3 worldDirection = moveDirection.normalized;
//             worldDirection.z = 0; // Z 성분 제거
//             
//             // 반사 방향 계산
//             Vector3 reflectedDirection = Vector3.Reflect(worldDirection, normal);
//             reflectedDirection.z = 0; // Z 성분 다시 제거
//             reflectedDirection.Normalize();
//             
//             // 반사된 월드 방향을 스크린 방향으로 변환
//             screenDirection = ConvertWorldDirectionToScreenDirection(reflectedDirection);
//             
//             // 바닥 충돌인 경우
//             if (normal.y > 0.5f)
//             {
//                 // 위쪽으로 더 강하게 튕기기
//                 screenDirection.y = Mathf.Abs(screenDirection.y) * groundBounceMultiplier;
//                 screenDirection = screenDirection.normalized;
//             }
//             
//             // 충돌 위치에서 약간 떨어진 지점으로 조정
//             Vector3 adjustedPos = hit.point + normal * 0.2f; // 충돌 표면에서 더 멀리 조정
//             adjustedPos.z = fixedZValue; // Z값 고정
//             screenPosition = mainCamera.WorldToScreenPoint(adjustedPos);
//             
//             // 대각선 방향 보장
//             EnsureDiagonalDirection();
//             
//             lastBounceTime = Time.time;
//             Debug.Log("오브젝트 충돌: " + hit.collider.name + ", 법선: " + normal);
//         }
//         
//         // 추가 바닥 검사 (바닥으로 빠지는 경우 방지)
//         PerformGroundCheck();
//     }
//     
//     /// <summary>
//     /// 바닥 검사 및 처리 (바닥으로 빠지는 경우 방지)
//     /// </summary>
//     private void PerformGroundCheck()
//     {
//         // 현재 월드 위치
//         Vector3 worldPos = ScreenToWorldPointWithFixedZ(screenPosition);
//         
//         // 아래 방향으로 레이캐스트
//         RaycastHit hit;
//         if (Physics.Raycast(worldPos + Vector3.up * 0.5f, Vector3.down, out hit, 1.0f, collisionLayers))
//         {
//             // 바닥에 매우 가깝거나 통과한 경우
//             if (hit.distance < 0.1f)
//             {
//                 // 위치 보정
//                 worldPos.y = hit.point.y + 0.1f;
//                 screenPosition = mainCamera.WorldToScreenPoint(worldPos);
//                 
//                 // 방향 보정 (위쪽 방향으로)
//                 if (screenDirection.y < 0.3f)
//                 {
//                     screenDirection.y = Mathf.Abs(screenDirection.y) * groundBounceMultiplier;
//                     screenDirection = screenDirection.normalized;
//                     lastBounceTime = Time.time;
//                     Debug.Log("바닥 검사에서 방향 보정 적용");
//                 }
//             }
//         }
//     }
//     
//     /// <summary>
//     /// 바닥에 멈춤 상태 확인 및 처리
//     /// </summary>
//     private void CheckIfStuck()
//     {
//         // 위치 변화 확인
//         float moveDistance = Vector2.Distance(screenPosition, lastScreenPosition);
//         
//         // 이동량이 너무 작은 경우
//         if (moveDistance < minMovementThreshold)
//         {
//             stuckTimer += Time.fixedDeltaTime;
//             
//             // 일정 시간 이상 이동이 없으면 강제 튕김
//             if (stuckTimer > stuckDetectionTime)
//             {
//                 // 랜덤 각도로 튕김 (대각선 방향, 주로 위쪽으로)
//                 float randomAngle = UnityEngine.Random.Range(30f, 60f);
//                 float dirX = (screenDirection.x >= 0) ? 1 : -1;
//                 
//                 // 새 방향 계산 (위쪽 대각선)
//                 screenDirection = new Vector2(
//                     dirX * Mathf.Cos(randomAngle * Mathf.Deg2Rad),
//                     Mathf.Sin(randomAngle * Mathf.Deg2Rad)
//                 ).normalized;
//                 
//                 // 약간 위치 조정하여 현재 위치에서 벗어나게 함
//                 Vector3 currentWorldPos = ScreenToWorldPointWithFixedZ(screenPosition);
//                 currentWorldPos.y += 0.5f; // 더 크게 조정
//                 screenPosition = mainCamera.WorldToScreenPoint(currentWorldPos);
//                 
//                 stuckTimer = 0f;
//                 lastBounceTime = Time.time;
//                 
//                 Debug.Log("멈춤 상태 감지! 강제 튕김 적용");
//             }
//         }
//         else
//         {
//             // 충분한 이동이 있으면 타이머 리셋
//             stuckTimer = 0f;
//         }
//         
//         // 현재 위치 저장
//         lastScreenPosition = screenPosition;
//     }
//     
//     /// <summary>
//     /// 오브젝트가 항상 바닥 위에 있도록 보장
//     /// </summary>
//     private void EnsureAboveGround()
//     {
//         // 현재 위치에서 아래로 레이캐스트
//         RaycastHit hit;
//         if (Physics.Raycast(
//                 transform.position + Vector3.up * 0.2f,
//                 Vector3.down,
//                 out hit,
//                 0.3f,
//                 collisionLayers))
//         {
//             // 바닥에 너무 가까이 있거나 아래로 내려가는 경우
//             if (hit.distance < 0.1f || screenDirection.y < 0)
//             {
//                 // 위치 보정
//                 Vector3 newPosition = transform.position;
//                 newPosition.y = hit.point.y + 0.1f;
//                 transform.position = newPosition;
//                 
//                 // 스크린 위치도 업데이트
//                 screenPosition = mainCamera.WorldToScreenPoint(newPosition);
//                 
//                 // 아래로 향하는 경우 방향 반전
//                 if (screenDirection.y < 0)
//                 {
//                     screenDirection.y = Mathf.Abs(screenDirection.y) * groundBounceMultiplier;
//                     screenDirection = screenDirection.normalized;
//                     lastBounceTime = Time.time;
//                     Debug.Log("바닥 관통 방지: 방향 반전 적용");
//                 }
//             }
//         }
//     }
//     
//     /// <summary>
//     /// 스크린 좌표를 고정 Z 값을 가진 월드 좌표로 변환
//     /// </summary>
//     private Vector3 ScreenToWorldPointWithFixedZ(Vector2 screenPos)
//     {
//         // 스크린 좌표와 Z 값을 사용하여 월드 좌표 계산
//         Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 
//             Vector3.Distance(mainCamera.transform.position, new Vector3(mainCamera.transform.position.x, mainCamera.transform.position.y, fixedZValue))));
//         
//         // Z 값을 고정
//         worldPos.z = fixedZValue;
//         
//         return worldPos;
//     }
//     
//     /// <summary>
//     /// 월드 방향을 스크린 방향으로 변환
//     /// </summary>
//     private Vector2 ConvertWorldDirectionToScreenDirection(Vector3 worldDir)
//     {
//         // XY 평면으로 방향 제한 및 정규화
//         worldDir.z = 0;
//         worldDir.Normalize();
//         
//         // 현재 월드 위치와 이동 후 위치
//         Vector3 worldPos = transform.position;
//         Vector3 worldTargetPos = worldPos + worldDir;
//         
//         // 두 위치를 스크린 좌표로 변환
//         Vector2 screenPos = mainCamera.WorldToScreenPoint(worldPos);
//         Vector2 screenTargetPos = mainCamera.WorldToScreenPoint(worldTargetPos);
//         
//         // 스크린 방향 계산 및 정규화
//         Vector2 direction = screenTargetPos - screenPos;
//         return direction.normalized;
//     }
//     
//     /// <summary>
//     /// 스크린 방향이 적절한 대각선 방향을 가지도록 보장
//     /// </summary>
//     private void EnsureDiagonalDirection()
//     {
//         // X와 Y 성분 모두 최소 임계값 이상이 되도록 보장
//         if (Mathf.Abs(screenDirection.x) < minDiagonalComponent)
//         {
//             screenDirection.x = (screenDirection.x >= 0) ? 
//                 minDiagonalComponent : -minDiagonalComponent;
//         }
//         
//         if (Mathf.Abs(screenDirection.y) < minDiagonalComponent)
//         {
//             screenDirection.y = (screenDirection.y >= 0) ? 
//                 minDiagonalComponent : -minDiagonalComponent;
//         }
//         
//         // 정규화
//         screenDirection = screenDirection.normalized;
//     }
//
//     
//     /// <summary>
//     /// 방향이 화면 중앙을 향하지 않도록 조정
//     /// </summary>
//     private void AdjustDirectionAwayFromCenter()
//     {
//         // 화면 중앙 좌표
//         Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
//         
//         // 현재 위치에서 화면 중앙으로의 방향
//         Vector2 dirToCenter = screenCenter - screenPosition;
//         dirToCenter.Normalize();
//         
//         // 현재 방향이 화면 중앙을 향하면 반전
//         float dotProduct = Vector2.Dot(screenDirection, dirToCenter);
//         if (dotProduct > 0.7f)
//         {
//             screenDirection = -screenDirection;
//             Debug.Log("방향이 화면 중앙을 향해 조정됨");
//         }
//     }
//     
//     #region 디버깅
//
//     #if UNITY_EDITOR
//     public void OnDrawGizmos()
//     {
//         if (!Application.isPlaying || !isActive || mainCamera == null) return;
//         
//         // 월드 위치 표시
//         Vector3 worldPos = transform.position;
//         
//         // 화면 전체를 덮는 영역 계산
//         Vector3 bottomLeft = ScreenToWorldPointWithFixedZ(new Vector2(0, 0));
//         Vector3 bottomRight = ScreenToWorldPointWithFixedZ(new Vector2(Screen.width, 0));
//         Vector3 topRight = ScreenToWorldPointWithFixedZ(new Vector2(Screen.width, Screen.height));
//         Vector3 topLeft = ScreenToWorldPointWithFixedZ(new Vector2(0, Screen.height));
//         
//         // 안쪽 사각형 (플레이 영역) 계산
//         Vector3 innerBL = ScreenToWorldPointWithFixedZ(new Vector2(edgeBounceBuffer, edgeBounceBuffer));
//         Vector3 innerBR = ScreenToWorldPointWithFixedZ(new Vector2(Screen.width - edgeBounceBuffer, edgeBounceBuffer));
//         Vector3 innerTR = ScreenToWorldPointWithFixedZ(new Vector2(Screen.width - edgeBounceBuffer, Screen.height - edgeBounceBuffer));
//         Vector3 innerTL = ScreenToWorldPointWithFixedZ(new Vector2(edgeBounceBuffer, Screen.height - edgeBounceBuffer));
//         
//         // 상단 영역 그리기
//         Handles.color = new Color(0.4f, 0.9f, 0.4f, 0.3f); // 반투명 초록색
//         Handles.DrawSolidRectangleWithOutline(
//             new Vector3[] { innerTL, innerTR, topRight, topLeft },
//             new Color(0.4f, 0.9f, 0.4f, 0.3f),
//             Color.clear
//         );
//         
//         // 하단 영역 그리기
//         Handles.DrawSolidRectangleWithOutline(
//             new Vector3[] { bottomLeft, bottomRight, innerBR, innerBL },
//             new Color(0.4f, 0.9f, 0.4f, 0.3f),
//             Color.clear
//         );
//         
//         // 왼쪽 영역 그리기
//         Handles.DrawSolidRectangleWithOutline(
//             new Vector3[] { bottomLeft, innerBL, innerTL, topLeft },
//             new Color(0.4f, 0.9f, 0.4f, 0.3f),
//             Color.clear
//         );
//         
//         // 오른쪽 영역 그리기
//         Handles.DrawSolidRectangleWithOutline(
//             new Vector3[] { bottomRight, topRight, innerTR, innerBR },
//             new Color(0.4f, 0.9f, 0.4f, 0.3f),
//             Color.clear
//         );
//         
//         // 내부 경계선 그리기
//         Handles.color = Color.blue;
//         Handles.DrawLine(innerBL, innerBR);
//         Handles.DrawLine(innerBR, innerTR);
//         Handles.DrawLine(innerTR, innerTL);
//         Handles.DrawLine(innerTL, innerBL);
//         
//         // 이동 방향 표시 (스크린 방향을 월드 방향으로 변환)
//         Vector3 worldDirection = CalculateWorldDirectionFromScreenDirection();
//         Gizmos.color = Color.green;
//         Gizmos.DrawRay(worldPos, worldDirection * 2.0f);
//         
//         // 이전 위치와 현재 위치 사이의 경로
//         Gizmos.color = Color.cyan;
//         Vector3 prevWorldPos = ScreenToWorldPointWithFixedZ(previousScreenPosition);
//         Gizmos.DrawLine(prevWorldPos, worldPos);
//         
//         // 정보 표시
//         Handles.Label(worldPos + Vector3.up * 0.5f,
//             "남은 시간: " + (bounceDuration - timer).ToString("F1") + "초" +
//             "\n멈춤 감지: " + stuckTimer.ToString("F1") + "초" +
//             "\n스크린 방향: " + screenDirection.ToString("F2") +
//             "\n경계 버퍼: " + edgeBounceBuffer.ToString("F0") + "px");
//     }
//     #endif
//     /// <summary>
//     /// 현재 스크린 방향에 대응하는 월드 방향 계산 (디버깅용)
//     /// </summary>
//     private Vector3 CalculateWorldDirectionFromScreenDirection()
//     {
//         // 현재 위치와 스크린 방향을 고려한 대상 위치
//         Vector2 targetScreenPos = screenPosition + screenDirection * 100;
//         
//         // 두 스크린 위치에 대한 월드 위치 계산
//         Vector3 worldPos = ScreenToWorldPointWithFixedZ(screenPosition);
//         Vector3 targetWorldPos = ScreenToWorldPointWithFixedZ(targetScreenPos);
//         
//         // 월드 방향 계산 및 정규화
//         Vector3 worldDirection = targetWorldPos - worldPos;
//         worldDirection.z = 0; // Z축 성분 제거
//         return worldDirection.normalized;
//     }
//     
//     #endregion
// }