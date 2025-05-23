using UnityEditor;
using UnityEngine;

public class AnimationEditorUtil
{
    // 마지막으로 포커싱한 게임오브젝트의 ID를 저장
    private static int lastFocusedObjectID = -1;
    // 포커싱 단계를 저장 (0, 1, 2)
    private static int focusStage = 0;
    
    public static void FocusOnGameObject(GameObject targetObject)
    {
        try
        {
            // null 체크
            if (targetObject == null)
                return;
            
            // 씬 뷰 카메라 가져오기
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
                return;
            
            // 같은 오브젝트인지 확인하고 단계 조절
            int currentObjectID = targetObject.GetInstanceID();
            if (currentObjectID == lastFocusedObjectID)
            {
                // 같은 오브젝트면 단계 증가
                focusStage = (focusStage + 1) % 3;
            }
            else
            {
                // 다른 오브젝트면 단계 초기화
                focusStage = 0;
                lastFocusedObjectID = currentObjectID;
            }
            
            // 대상 객체 위치 계산
            Vector3 objectPosition = targetObject.transform.position;
            float baseDistance = 2.0f; // 기본 거리 설정
            
            // 렌더러가 있는 경우 경계 계산
            var bounds = new Bounds(objectPosition, Vector3.one * 0.1f);
            bool hasBounds = false;
            
            var renderers = targetObject.GetComponentsInChildren<Renderer>();
            if (renderers != null && renderers.Length > 0)
            {
                foreach (var renderer in renderers)
                {
                    if (renderer != null)
                    {
                        bounds.Encapsulate(renderer.bounds);
                        hasBounds = true;
                    }
                }
            }
            
            // 경계 크기에 따라 거리 조정
            if (hasBounds)
            {
                baseDistance = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 2.0f;
            }
            
            // 거리 클램핑 (기본 계산된 거리를 먼저 클램핑)
            float clampedBaseDistance = Mathf.Clamp(baseDistance, 0.5f, 5.0f);
            
            // 클램핑된 거리에 스테이지별 배율 적용
            float stageDistance;
            switch (focusStage)
            {
                case 0: // 스테이지 1: 원거리 (기본 거리의 1.5배)
                    stageDistance = clampedBaseDistance * 1.5f;
                    break;
                case 1: // 스테이지 2: 중간 거리 (기본 거리의 0.8배)
                    stageDistance = clampedBaseDistance * 0.8f;
                    break;
                case 2: // 스테이지 3: 근거리 (기본 거리의 0.3배)
                    stageDistance = clampedBaseDistance * 0.3f;
                    break;
                default: // 기본값
                    stageDistance = clampedBaseDistance;
                    break;
            }
            
            // 씬 뷰 카메라 설정
            sceneView.LookAt(
                objectPosition,                // 바라볼 위치
                Quaternion.Euler(30f, 135f, 0f), // 카메라 회전 (위에서 45도 각도로)
                stageDistance,                 // 거리
                false,                         // 직교 뷰 사용 안함
                false                          // 애니메이션 없이 즉시 이동
            );
            
            // 씬 뷰 업데이트
            sceneView.Repaint();
            
            // 선택 상태는 유지
            Selection.activeGameObject = targetObject;
        }
        catch (System.Exception ex)
        {
            // 에러가 발생해도 안전하게 처리
            Debug.LogWarning("포커싱 중 오류 발생: " + ex.Message);
            
            // 에러 발생 시 기본 값으로 초기화
            focusStage = 0;
            lastFocusedObjectID = -1;
            
            // 기본 방식으로 선택
            if (targetObject != null)
                Selection.activeGameObject = targetObject;
        }
    }
}