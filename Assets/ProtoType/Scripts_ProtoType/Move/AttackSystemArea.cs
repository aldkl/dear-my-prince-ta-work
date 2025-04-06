using UnityEngine;
using System;
using System.Collections;

public class AttackSystemArea : MonoBehaviour
{
    [Header("Attack Areas")]
    [SerializeField] private GameObject normalAttackArea1;
    [SerializeField] private GameObject normalAttackArea2;
    [SerializeField] private GameObject normalAttackArea3;
    [SerializeField] private GameObject jumpAttackArea;
    [SerializeField] private GameObject dashAttackArea;

    // 현재 활성화된 공격 영역
    private GameObject currentAttackArea = null;

    // 참조
    private Animator animator;
    private AttackSystem attackSystem;
    private PlayerAttackArea[] attackAreas = new PlayerAttackArea[5];

    // 이벤트
    public event Action<Collider> OnMonsterHit;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        
        // 부모 오브젝트에서 AttackSystem 찾기
        attackSystem = GetComponentInParent<AttackSystem>();
        
        if (attackSystem == null)
        {
            Debug.LogError("AttackSystem을 찾을 수 없습니다!");
        }
        
        // 모든 공격 영역 초기화
        InitializeAttackAreas();
        
        // 필수 컴포넌트 확인
        ValidateComponents();
    }

    private void InitializeAttackAreas()
    {
        // 공격 영역 오브젝트 배열 초기화
        GameObject[] attackAreaObjects = {
            normalAttackArea1,
            normalAttackArea2,
            normalAttackArea3,
            jumpAttackArea,
            dashAttackArea
        };

        // 모든 공격 영역에 대한 컴포넌트 가져오기 및 이벤트 설정
        for (int i = 0; i < attackAreaObjects.Length; i++)
        {
            if (attackAreaObjects[i] != null)
            {
                PlayerAttackArea area = attackAreaObjects[i].GetComponent<PlayerAttackArea>();
                if (area != null)
                {
                    attackAreas[i] = area;
                    area.MonsterHit += OnAreaMonsterHit;
                }
                else
                {
                    Debug.LogWarning($"PlayerAttackArea 컴포넌트가 없습니다: {attackAreaObjects[i].name}");
                }
                
                // 시작 시 모든 공격 영역 비활성화
                attackAreaObjects[i].SetActive(false);
            }
            else
            {
                Debug.LogWarning($"공격 영역 {i+1}이 할당되지 않았습니다.");
            }
        }
    }

    private void ValidateComponents()
    {
        if (animator == null) Debug.LogWarning("Animator 컴포넌트가 없습니다.");
        
        // 모든 공격 영역 검증
        if (normalAttackArea1 == null) Debug.LogWarning("normalAttackArea1이 할당되지 않았습니다.");
        if (normalAttackArea2 == null) Debug.LogWarning("normalAttackArea2가 할당되지 않았습니다.");
        if (normalAttackArea3 == null) Debug.LogWarning("normalAttackArea3이 할당되지 않았습니다.");
        if (jumpAttackArea == null) Debug.LogWarning("jumpAttackArea가 할당되지 않았습니다.");
        if (dashAttackArea == null) Debug.LogWarning("dashAttackArea가 할당되지 않았습니다.");
    }

    private void OnDestroy()
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        for (int i = 0; i < attackAreas.Length; i++)
        {
            if (attackAreas[i] != null)
            {
                attackAreas[i].MonsterHit -= OnAreaMonsterHit;
            }
        }
    }

    private void OnAreaMonsterHit(Collider monsterCollider)
    {
        // AttackSystem으로 충돌 이벤트 전달
        OnMonsterHit?.Invoke(monsterCollider);
    }

    // 활성화된 공격 영역 변경
    public void SetActiveAttackArea(GameObject newAttackArea)
    {
        // 현재 활성화된 공격 영역이 있다면 비활성화
        if (currentAttackArea != null && currentAttackArea.activeSelf)
        {
            currentAttackArea.SetActive(false);
        }
        
        // 새 공격 영역 활성화
        if (newAttackArea != null)
        {
            newAttackArea.SetActive(true);
            currentAttackArea = newAttackArea;
        }
    }
    

    // 점프 공격 애니메이션 이벤트용 함수
    public void AniEventJumpAttackStart()
    {
        SetActiveAttackArea(jumpAttackArea);
        Debug.Log("애니메이션 이벤트: 점프 공격 시작");
    }
    
    // 점프 공격 애니메이션 이벤트용 함수
    public void AniEventJumpAttackEnd()
    {
        SetActiveAttackArea(null);
        Debug.Log("애니메이션 이벤트: 점프 공격 종료");
        attackSystem.AniEventJumpAttackEnd();
    }
    
    // 대시 공격 애니메이션 이벤트용 함수
    public void AniEventDashAttackStart()
    {
        SetActiveAttackArea(dashAttackArea);
        Debug.Log("애니메이션 이벤트: 대시 공격 시작");
    }
    
    // 대시 공격 애니메이션 이벤트용 함수
    public void AniEventDashAttackEnd()
    {
        SetActiveAttackArea(null);
        Debug.Log("애니메이션 이벤트: 대시 공격 종료");
        attackSystem.AniEventDashAttackEnd();
    }
    
    // 일반 공격 애니메이션 이벤트 함수
    public void AniEventAttackStart()
    {
        int comboCount = animator.GetInteger("ComboCount");
        
        // 현재 콤보 단계에 따라 적절한 공격 영역 활성화
        switch (comboCount)
        {
            case 1:
                SetActiveAttackArea(normalAttackArea1);
                Debug.Log("기본 공격 1단계 범위 활성화");
                break;
            case 2:
                SetActiveAttackArea(normalAttackArea2);
                Debug.Log("기본 공격 2단계 범위 활성화");
                break;
            case 3:
                SetActiveAttackArea(normalAttackArea3);
                Debug.Log("기본 공격 3단계 범위 활성화");
                break;
        }
    }

    public void AniEventAttackArea()
    {
        // 현재 활성화된 공격 영역 비활성화
        SetActiveAttackArea(null);
        Debug.Log("공격 범위 비활성화");
    }
    
    public void AniEventAttackComboStart()
    {
        attackSystem.AniEventAttackComboStart();
    }

    public void AniEventAttackComboEnd()
    {
        attackSystem.AniEventAttackComboEnd();
    }

    public void AniEventAttackComboNext()
    {
        attackSystem.AniEventAttackComboNext();
    }
    
    public void AniEventAttackEnd()
    {
        attackSystem.AniEventAttackEnd();
    }

    // 모든 공격 영역 비활성화
    public void DisableAllAttackAreas()
    {
        SetActiveAttackArea(null);
    }
}