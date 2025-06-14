using System.Collections;
using UnityEngine;

public class TestSaccoAnimation : MonoBehaviour
{
    // 애니메이터 컴포넌트
    private Animator animator;
    
    // 인스펙터에서 조절 가능한 딜레이 시간
    [SerializeField] private float delayBetweenAnimations = 2.0f;
    
    // 애니메이션 진행 중인지 확인하는 플래그
    private bool isPlayingAnimation = false;
    
    // NextTrigger 파라미터 이름
    private const string NEXT_TRIGGER = "NextTrigger";
    
    void Start()
    {
        // 애니메이터 컴포넌트 가져오기
        animator = GetComponent<Animator>();
        
        if (animator == null)
        {
            Debug.LogError("애니메이터 컴포넌트를 찾을 수 없습니다!");
            return;
        }
        
        // 시작 시 자동으로 애니메이션 시작
        StartAnimationSequence();
    }
    
    // 애니메이션 시퀀스 시작
    public void StartAnimationSequence()
    {
        if (!isPlayingAnimation)
        {
            StartCoroutine(PlayAnimationSequence());
        }
    }
    
    // 애니메이션 시퀀스를 재생하는 코루틴
    private IEnumerator PlayAnimationSequence()
    {
        isPlayingAnimation = true;
        
        while (true) // 루핑을 위한 무한 루프
        {
            // NextTrigger 트리거 설정
            animator.SetTrigger(NEXT_TRIGGER);
            
            // 다음 애니메이션 전까지 설정된 시간만큼 대기
            yield return new WaitForSeconds(delayBetweenAnimations);
        }
    }
    
    // 애니메이션 시퀀스 중지
    public void StopAnimationSequence()
    {
        if (isPlayingAnimation)
        {
            StopAllCoroutines();
            isPlayingAnimation = false;
        }
    }
    
    // 딜레이 시간 변경 메서드 (외부에서 호출 가능)
    public void SetDelayTime(float newDelay)
    {
        if (newDelay > 0)
        {
            delayBetweenAnimations = newDelay;
        }
    }
}