using UnityEngine;

/// <summary>
/// 마우스 위치를 월드 좌표로 변환하는 클래스 (화면 공간 기준)
/// </summary>
public class MousePositionCalculator
{
    private Camera mainCamera;
    private LayerMask groundLayer;
    private float minHeightFromGround;
    
    public MousePositionCalculator(Camera camera, LayerMask ground, float heightFromGround)
    {
        mainCamera = camera;
        groundLayer = ground;
        minHeightFromGround = heightFromGround;
    }
    
    /// <summary>
    /// 마우스 위치를 월드 좌표로 변환하여 반환 (화면 공간 기준)
    /// 캐릭터의 z 값을 기준으로 고정된 z 거리를 유지
    /// </summary>
    public Vector3 GetMouseWorldPosition(Transform characterTransform)
    {
        // 캐릭터의 z 위치 기준으로 카메라에서의 거리 계산
        float characterZ = characterTransform.position.z;
        float zDistance = Mathf.Abs(mainCamera.transform.position.z - characterZ);
        
        // 마우스 스크린 좌표
        Vector3 mouseScreenPos = Input.mousePosition;
        
        // 스크린 좌표를 월드 좌표로 변환 (고정된 Z 거리 사용)
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(
            new Vector3(mouseScreenPos.x, mouseScreenPos.y, zDistance)
        );
        
        // Z 좌표를 캐릭터와 동일하게 고정
        worldPos.z = characterZ;
        
        // 높이 제한 적용 (필요한 경우에만)
        if (ApplyGroundHeightLimit())
        {
            float groundHeight = GetGroundHeight(worldPos);
            if (worldPos.y < groundHeight)
            {
                worldPos.y = groundHeight;
            }
        }
        
        // 디버그용
        Debug.DrawLine(characterTransform.position, worldPos, Color.yellow, 0.5f);
        
        return worldPos;
    }
    
    /// <summary>
    /// 지정된 위치의 지면 높이를 구함
    /// </summary>
    private float GetGroundHeight(Vector3 position)
    {
        RaycastHit hit;
        float heightOffset = 10f;
        
        // 위에서 아래로 레이캐스트
        if (Physics.Raycast(
            new Vector3(position.x, position.y + heightOffset, position.z),
            Vector3.down,
            out hit,
            heightOffset * 2f,
            groundLayer))
        {
            return hit.point.y + minHeightFromGround;
        }
        
        // 지면이 없으면 원래 높이 유지
        return position.y;
    }
    
    /// <summary>
    /// 높이 제한을 적용할지 여부 결정
    /// 필요에 따라 이 메서드를 재정의하거나 설정값으로 제어 가능
    /// </summary>
    private bool ApplyGroundHeightLimit()
    {
        // 기본값으로는 높이 제한 비활성화 (화면 공간 이동을 방해하지 않음)
        return false;
    }
}