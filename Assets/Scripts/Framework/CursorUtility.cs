using UnityEngine;
using UnityEngine.InputSystem;

public static class CursorUtility
{
    /// <summary>
    /// 월드 위치 좌표를 화면 좌표로 변환한 후 마우스 커서를 해당 위치로 이동시킵니다.
    /// </summary>
    /// <param name="worldPosition">월드 공간의 3D 위치</param>
    /// <param name="camera">좌표 변환에 사용할 카메라 (null인 경우 Camera.main 사용)</param>
    /// <returns>변환된 화면 좌표</returns>
    public static Vector2 WarpCursorToWorldPosition(Vector3 worldPosition, Camera camera = null)
    {
        if (camera == null)
            camera = Camera.main;

        if (camera == null)
        {
            Debug.LogError("CursorUtility: No camera found for coordinate conversion");
            return Vector2.zero;
        }

        // 월드 좌표를 화면 좌표로 변환
        Vector3 screenPos = camera.WorldToScreenPoint(worldPosition);
        
        // Unity의 화면 좌표계와 마우스 커서 좌표계를 일치시킴
        Vector2 cursorPos = new Vector2(screenPos.x, screenPos.y);
        
        // 커서가 화면 밖으로 나가지 않도록 클램핑
        cursorPos.x = Mathf.Clamp(cursorPos.x, 0, Screen.width);
        cursorPos.y = Mathf.Clamp(cursorPos.y, 0, Screen.height);
        
        // 마우스 커서 위치 이동
        if (Mouse.current != null)
        {
            Mouse.current.WarpCursorPosition(cursorPos);
        }
        
        return cursorPos;
    }
    
    /// <summary>
    /// 특정 게임 오브젝트의 위치로 마우스 커서를 이동시킵니다.
    /// </summary>
    /// <param name="targetObject">대상 게임 오브젝트</param>
    /// <param name="offset">추가적인 오프셋 (로컬 공간)</param>
    /// <param name="camera">좌표 변환에 사용할 카메라 (null인 경우 Camera.main 사용)</param>
    /// <returns>변환된 화면 좌표</returns>
    public static Vector2 WarpCursorToGameObject(GameObject targetObject, Vector3 offset = default, Camera camera = null)
    {
        if (targetObject == null)
        {
            Debug.LogError("CursorUtility: Target GameObject is null");
            return Vector2.zero;
        }
        
        Vector3 targetPosition = targetObject.transform.position + offset;
        return WarpCursorToWorldPosition(targetPosition, camera);
    }
    
    /// <summary>
    /// 화면의 정규화된 위치(0~1)로 마우스 커서를 이동시킵니다.
    /// </summary>
    /// <param name="normalizedPosition">정규화된 화면 위치 (0,0: 좌측 하단, 1,1: 우측 상단)</param>
    /// <returns>실제 픽셀 좌표</returns>
    public static Vector2 WarpCursorToNormalizedScreenPosition(Vector2 normalizedPosition)
    {
        Vector2 pixelPosition = new Vector2(
            normalizedPosition.x * Screen.width,
            normalizedPosition.y * Screen.height
        );
        
        if (Mouse.current != null)
        {
            Mouse.current.WarpCursorPosition(pixelPosition);
        }
        
        return pixelPosition;
    }
    
    /// <summary>
    /// RectTransform의 위치로 마우스 커서를 이동시킵니다.
    /// </summary>
    /// <param name="rectTransform">대상 UI 요소의 RectTransform</param>
    /// <param name="canvas">UI가 속한 Canvas (null인 경우 자동 탐색)</param>
    /// <returns>변환된 화면 좌표</returns>
    public static Vector2 WarpCursorToUIElement(RectTransform rectTransform, Canvas canvas = null)
    {
        if (rectTransform == null)
        {
            Debug.LogError("CursorUtility: RectTransform is null");
            return Vector2.zero;
        }
        
        // Canvas를 자동으로 찾기
        if (canvas == null)
            canvas = rectTransform.GetComponentInParent<Canvas>();
            
        if (canvas == null)
        {
            Debug.LogError("CursorUtility: Cannot find Canvas for the RectTransform");
            return Vector2.zero;
        }
        
        // RectTransform의 중앙 위치 가져오기
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        
        // 네 모서리의 중심점 계산
        Vector3 centerWorld = (corners[0] + corners[1] + corners[2] + corners[3]) / 4f;
        
        // Screen Space - Overlay Canvas
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, centerWorld);
            
            if (Mouse.current != null)
            {
                Mouse.current.WarpCursorPosition(screenPos);
            }
            
            return screenPos;
        }
        // Screen Space - Camera 또는 World Space Canvas
        else
        {
            Camera canvasCamera = canvas.worldCamera;
            if (canvasCamera == null)
                canvasCamera = Camera.main;
                
            if (canvasCamera == null)
            {
                Debug.LogError("CursorUtility: No camera found for UI coordinate conversion");
                return Vector2.zero;
            }
            
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(canvasCamera, centerWorld);
            
            if (Mouse.current != null)
            {
                Mouse.current.WarpCursorPosition(screenPos);
            }
            
            return screenPos;
        }
    }
}