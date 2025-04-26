using UnityEngine;

public class ShakeProgressUI : MonoBehaviourSingleton<ShakeProgressUI>
{
    [SerializeField] private bool rotateClockWise;
    // 진행 상태를 직접 설정 (0-1 사이)
    public void SetProgress(float progress)
    {
        if(progress > 1)
            transform.rotation = Quaternion.identity;
        else
            transform.rotation = Quaternion.Euler(0,0,rotateClockWise ? -360 * progress : 360 * progress);
    }
    
    // 진행 상태 리셋
    public void ResetProgress()
    {
        transform.rotation = Quaternion.Euler(0,0,0);
    }
}