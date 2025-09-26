using UnityEngine;

public class SupporterAnimationController : MonoBehaviour
{
    private Animator animator;
    private MovementPhysics parentMovement;
    private Transform parentTransform;

    [SerializeField] private bool bIsLeftHash;

    void Awake()
    {
        // 부모가 끊어지기 전에 캐싱
        parentTransform = transform.parent;
        if (parentTransform != null)
        {
            parentMovement = parentTransform.GetComponent<MovementPhysics>();
        }
        animator = GetComponent<Animator>();

        bIsLeftHash = false;
    }

    void Update()
    {
        if (parentMovement == null || animator == null) return;

        bIsLeftHash = parentMovement.IsRight;
        // 부모의 IsRight에 따라 bIsLeft 파라미터 동기화
        AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, bIsLeftHash ? 0 : 1);

        // 부모 회전 처리 복제
        Vector3 directionToFace = parentTransform.forward; 
        // parentMovement에서 directionToFace를 직접 가져올 수 있다면 그 값 사용
        if (directionToFace.magnitude > 0.1f)
        {
            transform.rotation = Quaternion.LookRotation(directionToFace);
        }
    }
}