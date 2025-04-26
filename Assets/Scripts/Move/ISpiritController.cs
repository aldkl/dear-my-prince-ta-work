using UnityEngine;

/// <summary>
/// 정령 컨트롤러의 인터페이스
/// </summary>
public interface ISpiritController
{
    /// <summary>
    /// 지정된 월드 좌표로 이동
    /// </summary>
    void MoveToPoint(Vector3 worldPoint);
    
    /// <summary>
    /// 마우스 위치로 이동
    /// </summary>
    bool MoveToMousePosition();
    
    /// <summary>
    /// 원형 경로 이동 시작
    /// </summary>
    void StartCirclePath(Vector3 center);
    
    /// <summary>
    /// 플레이어 따라가기 상태로 복귀
    /// </summary>
    void ReturnToFollowing();
}