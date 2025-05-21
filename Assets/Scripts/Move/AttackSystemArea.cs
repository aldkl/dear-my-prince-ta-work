using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LogSystem;

public class AttackSystemArea : MonoBehaviour
{
    [Header("Attack Areas")]
    [Header("Normal Attack Areas")]
    [SerializeField]private AttackAreaAndObjPair[] normalAttackAndObjPairs;
    [Header("Jump Attack Areas")]
    [SerializeField]private AttackAreaAndObjPair[] jumpAttackAndObjPairs;
    [Header("Dash Attack Areas")]
    [SerializeField]private AttackAreaAndObjPair[] dashAttackAndObjPairs;
    private GameObject currentAttackArea = null;

    [Header("ParticleTransformData")] 
    [SerializeField]
    private ParticleTransformData particleTransformData;

    [Header("Attack Statement Variables")] 
    public bool isAttacking = false;
    
    [Serializable]
    private struct AttackAreaAndObjPair
    {
        public PlayerAttackArea area;
        public GameObject obj;
    }
    
    // 참조
    private Animator animator;
    private AttackSystem attackSystem;
        
    // 이벤트
    public event Action<Collider> OnMonsterHit;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        
        // 부모 오브젝트에서 AttackSystem 찾기
        attackSystem = GetComponentInParent<AttackSystem>();
        attackSystem.OnAttackStart += OnAttackStart;
        if (attackSystem == null)
        {
            Debug.LogError("AttackSystem을 찾을 수 없습니다!");
        }
        
        // 모든 공격 영역 초기화
        InitializeAttackAreas(normalAttackAndObjPairs);
        InitializeAttackAreas(jumpAttackAndObjPairs);
        InitializeAttackAreas(dashAttackAndObjPairs);
        
        // 필수 컴포넌트 확인
        ValidateComponents();
        SetAnimationInfo();
    }

    private void SetAnimationInfo()
    {
        //// Attack_1_L 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_L", AniEventAttackComboStart, 0.000f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_L", AniEventAttackStart, 0.167f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_L", AniEventAttackArea, 0.233f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_L", AniEventAttackComboEnd, 0.333f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_L", AniEventAttackComboNext, 0.367f);
        //
        // // Attack_1_R 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_R", AniEventAttackComboStart, 0.000f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_R", AniEventAttackStart, 0.167f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_R", AniEventAttackArea, 0.233f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_R", AniEventAttackComboEnd, 0.333f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_1_R", AniEventAttackComboNext, 0.367f);
        //
        // // Attack_2_L 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_L", AniEventAttackComboStart, 0.000f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_L", AniEventAttackStart, 0.100f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_L", AniEventAttackArea, 0.133f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_L", AniEventAttackComboEnd, 0.183f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_L", AniEventAttackComboNext, 0.217f);
        //
        // // Attack_2_R 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_R", AniEventAttackComboStart, 0.000f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_R", AniEventAttackStart, 0.100f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_R", AniEventAttackArea, 0.133f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_R", AniEventAttackComboEnd, 0.183f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_2_R", AniEventAttackComboNext, 0.217f);
        //
        // // Attack_3_L 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_L", AniEventAttackComboStart, 0.000f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_L", AniEventAttackStart, 0.217f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_L", AniEventAttackArea, 0.267f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_L", AniEventAttackComboEnd, 0.300f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_L", AniEventAttackComboNext, 0.317f);
        //
        // // Attack_3_R 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_R", AniEventAttackComboStart, 0.000f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_R", AniEventAttackStart, 0.217f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_R", AniEventAttackArea, 0.267f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_R", AniEventAttackComboEnd, 0.300f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_3_R", AniEventAttackComboNext, 0.317f);
        //
        // // Attack_4_L 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_4_L", AniEventAttackStart, 0.533f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_4_L", AniEventAttackArea, 0.600f);
        //
        // // Attack_4_R 애니메이션 이벤트 등록
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_4_R", AniEventAttackStart, 0.533f);
        // AnimationEventManager.Instance.RegisterEvent(animator, "Attack_4_R", AniEventAttackArea, 0.600f);
    }

    private void OnDisable()
    {
        attackSystem.OnAttackStart -= OnAttackStart;
    }

    private void InitializeAttackAreas(AttackAreaAndObjPair[] pairs)
    {
        // 모든 공격 영역에 대한 컴포넌트 가져오기 및 이벤트 설정
        for (int i = 0; i < pairs.Length; i++)
        {
            var obj = pairs[i].obj;
            var area = pairs[i].area;
            if (pairs[i].obj != null && pairs[i].obj)
            {
                area.MonsterHit += OnAreaMonsterHit;
                // 시작 시 공격 영역 비활성화
                obj.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"공격 영역 {i}이 할당되지 않았습니다.");
            }
        }
    }

    private void ValidateComponents()
    {
        if (animator == null) Debug.LogWarning("Animator 컴포넌트가 없습니다.");

        ValidateAttackArea(normalAttackAndObjPairs, "normalAttack");
        ValidateAttackArea(jumpAttackAndObjPairs, "JumpAttack");
        ValidateAttackArea(dashAttackAndObjPairs, "dashAttack");
    }

    private static void ValidateAttackArea(AttackAreaAndObjPair[] pairs, string type)
    {
        // 모든 공격 영역 검증
        foreach (var pair in pairs)
        {
            if(pair.area == null || pair.obj == null)
                DevLog.LogWarning($"{type} pair 가 올바르게 할당 되지 않았습니다");
        }
    }

    private void OnDestroy()
    {
        ReleaseEvents();
    }

    private void ReleaseEvents()
    {
        ReleaseOnHitEvents(normalAttackAndObjPairs);
        ReleaseOnHitEvents(jumpAttackAndObjPairs);
        ReleaseOnHitEvents(dashAttackAndObjPairs);
    }

    private void ReleaseOnHitEvents(AttackAreaAndObjPair[] pairs)
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        for (int i = 0; i < pairs.Length; i++)
        {
            if (pairs[i].area != null)
            {
                pairs[i].area.MonsterHit -= OnAreaMonsterHit;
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
        SetActiveAttackArea(jumpAttackAndObjPairs[0].obj);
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
        SetActiveAttackArea(dashAttackAndObjPairs[0].obj);
        Debug.Log("애니메이션 이벤트: 대시 공격 시작");
    }
    
    // 대시 공격 애니메이션 이벤트용 함수
    public void AniEventDashAttackEnd()
    {
        SetActiveAttackArea(null);
        Debug.Log("애니메이션 이벤트: 대시 공격 종료");
        attackSystem.AniEventDashAttackEnd();
    }

    public void AniEventAttackStart()
    {
        // 콤보는 카운트는 1부터 시작함(인덱스면 -1 해야함)
        int comboCount = attackSystem.currentComboCount;
        var safeCount = Mathf.Clamp(comboCount -1, 0, normalAttackAndObjPairs.Length - 1);
        // 현재 콤보 단계에 따라 적절한 공격 영역 활성화
        SetActiveAttackArea(normalAttackAndObjPairs[safeCount].obj);
    }
    // 일반 공격 애니메이션 이벤트 함수
    public void OnAttackStart()
    {
        // 콤보는 카운트는 1부터 시작함(인덱스면 -1 해야함)
        int comboCount = attackSystem.currentComboCount;
        var safeCount = Mathf.Clamp(comboCount - 1, 0, normalAttackAndObjPairs.Length - 1);
        // 현재 콤보 단계에 따라 적절한 공격 영역 활성화

        Quaternion rotationOffset = Quaternion.Euler(0, -90, 0);
        Vector3 position = new Vector3(0, 0.384f, -0.561f);
        int addL = 0;
        if (AnimationUtil.GetFloat(animator, ParamHash.BLeftTrue) == 1)
        {
            addL = 4;
            rotationOffset = Quaternion.Euler(0, 90, 0);
        }

        var particle = particleTransformData.particles[safeCount + addL];
        if (safeCount != 3)
            ParticleManager.Instance.PlayParticleWithDelayAsync("character_sword", particle.position, 0.2f,
                particle.rotation, transform, changeRotation: true).Forget();
        else
        {
            ParticleManager.Instance.PlayParticleWithDelayAsync("character_sword", particle.position, 0.6f,
                particle.rotation, transform, changeRotation: true).Forget();
            ParticleManager.Instance.PlayParticleWithDelayAsync("slash_point_eff", position, 0.1f,
                rotationOffset, transform, changeRotation: true).Forget();
        }
    }


    public void AniEventAttackAreaStart4()
    {
        SetActiveAttackArea(normalAttackAndObjPairs[3].obj);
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
    

    // 모든 공격 영역 비활성화
    public void DisableAllAttackAreas()
    {
        SetActiveAttackArea(null);
    }
}