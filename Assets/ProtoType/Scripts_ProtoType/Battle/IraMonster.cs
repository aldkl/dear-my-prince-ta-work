using UnityEngine;
using System.Collections;
using Cysharp.Threading.Tasks;
using DG.Tweening;

// MonsterBase를 상속받은 Ira 클래스
public class IraMonster : MonsterBase
{
    [SerializeField] private ParticleSystem hitEffect;
    [SerializeField] private ParticleSystem deathEffect;
    [SerializeField] private ParticleSystem StunEffect;
    
    protected override void Awake()
    {
        base.Awake();
    }
    
    private void Start()
    {
        // 추가 초기화 작업
    }
    
    // IraMonster.cs에 추가:
    private void FixedUpdate()
    {
        Move();
        
        
        float currentPercent = (currentHealth / (float)maxHealth) * 100f;
        if (currentPercent <= 50 && isStunned == false && !isOnceStunned)
        {
            Stun(stunTime); //스턴 Once를 넣어서 한번만 가능하게 해뒀음 변경해야함
        }
    }


    public override void Move()
    {
        // 추적 상태일 때만 이동 처리
        if (!IsCatching && isChasing && !isStunned && !isDieing)
        {
            // 목표 방향 계산 (Y축은 유지)
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;
        
            if (direction.magnitude > 0.1f)
            {
                // 이동 애니메이션 재생
                //animator.SetBool("Moving", true);
            
                // 타겟 방향으로 이동
                rb.MovePosition(Vector3.Lerp(transform.position, targetPosition, moveSpeed * Time.deltaTime));
            }
            else
            {
                // 목표에 도달하면 이동 애니메이션 중지
                //animator.SetBool("Moving", false);
            }
        }
        else
        {
            // 추적 중이 아니면 이동 애니메이션 중지
            //animator.SetBool("Moving", false);
        }
    }
    // 피격 구현
    public override void Hit(int damage)
    {
        TakeDamage(damage);
        // 히트 이펙트 재생
        //if (hitEffect != null)
        //    hitEffect.Play();
        meshRenderer.material.SetFloat("_FresnalValue", 1);
        
        StartCoroutine(ResetHitEffect(0.2f));
        // 히트 애니메이션 재생
        //animator.SetTrigger("Hit");d
    }
    private IEnumerator ResetHitEffect(float hitEffectDuration)
    {
        yield return new WaitForSeconds(hitEffectDuration);
        
        meshRenderer.material.SetFloat("_FresnalValue", 0);
    }
    
    
    
    // 사망 구현
    public override void Die()
    {
        
        
        // 사망 이펙트 재생
        if (deathEffect != null)
            deathEffect.Play();
        
        // 사망 애니메이션 재생
        //animator.SetTrigger("Die");
        isDieing = true;
        meshRenderer.material.DOFloat(1.0f, "_DissolveAlpha", 1.5f);
        
        
        
        // 일정 시간 후 오브젝트 파괴
        Destroy(gameObject, 1.5f);
    }


    // 공격 패턴 구현
    public override void Attack(int attackType)
    {
        // 현재 기절 상태면 공격하지 않음
        if (isStunned)
            return;
            
        // 공격 애니메이션 재생
        //animator.SetTrigger("Attack");
        Debug.Log("몬스터 공격중!!!!");
        // 예시 공격 패턴 (실제 구현은 더 복잡하겠지만 간단히 작성)
        StartCoroutine(AttackRoutine());
    }
    
    private IEnumerator AttackRoutine()
    {
        // 공격 준비 모션
        yield return new WaitForSeconds(0.5f);
        
        // 공격 범위 내의 플레이어 찾기
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, 2f);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Player"))
            {
                // 플레이어에게 데미지 주기
                break;
            }
        }
    }
    
    // 기절 구현
    public override void Stun(float duration)
    {
        // 이미 기절 상태라면 무시
        if (isStunned)
            return;

        StunRoutine(duration).Forget();
    }
    
    private async UniTask StunRoutine(float duration)
    {
        // 기절 상태 설정
        isStunned = true;
        isOnceStunned = true;
        
        
        StunEffect = await ParticleManager.Instance.PlayParticleAsync("stun", new Vector3(0.0f, 0.5f, 0.0f), Quaternion.identity, transform);
        // 기절 애니메이션 재생
        //animator.SetBool("Stunned", true);
        
        // 지정된 시간동안 대기
        await UniTask.WaitForSeconds(duration);
        
        // 기절 상태 해제
        isStunned = false;
        ParticleManager.Instance.StopParticle(StunEffect);
        //animator.SetBool("Stunned", false);
    }
    
    // 회전 구현
    public override void RotateTo(Vector3 targetDirection)
    {
        // 기절 상태면 회전하지 않음
        if (isStunned)
            return;
            
        if (targetDirection != Vector3.zero)
        {
            // 타겟 방향으로 부드럽게 회전
            //Debug.Log("몬스터 회전중!!!!" + targetDirection);
            Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
    
    // 원래 위치로 돌아가는 기능 구현
    public override void ReturnToOriginalPosition()
    {
        // 기절 상태면 이동하지 않음
        if (isStunned)
            return;
            
        StartCoroutine(ReturnRoutine());
    }
    public override void SetAniTrigger(string trigger)
    {
        
    }
    private IEnumerator ReturnRoutine()
    {
        // 이동 애니메이션 시작
        //animator.SetBool("Moving", true);
        
        // 원래 위치까지의 방향 계산
        Vector3 direction = originalPosition - transform.position;
        
        // 원래 위치에 도달할 때까지 이동
        while (direction.magnitude > 0.1f)
        {
            // 방향 재계산
            direction = originalPosition - transform.position;
            
            // 원래 위치 방향으로 회전
            RotateTo(direction.normalized);
            
            // 원래 위치 방향으로 이동
            transform.position = Vector3.MoveTowards(transform.position, originalPosition, moveSpeed * Time.deltaTime);
            
            yield return null;
        }
        
        // 이동 애니메이션 종료
        //animator.SetBool("Moving", false);
    }
    
}