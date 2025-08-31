using System;
using UnityEngine;

public class CameraConfinersBox : MonoBehaviour
{
    [SerializeField] private BoxCollider childBoxCollider; // 자식의 Box Collider
    [SerializeField] private bool showGizmos = true; // 기본값을 true로 설정
    private BoxCollider myBoxCollider; // 자신의 Box Collider
    
    public bool IsPlayerInside { get; private set; }
    public BoxCollider ChildCollider => childBoxCollider;
    private void OnEnable()
    {
        // 컴포넌트들을 초기화합니다
        myBoxCollider = GetComponent<BoxCollider>();
    }
    
    private void Awake()
    {
        if (myBoxCollider == null)
            myBoxCollider = GetComponent<BoxCollider>();
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            IsPlayerInside = true;
            CameraManager.Instance.SetConfinerBox(childBoxCollider);
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            IsPlayerInside = false;
            CameraManager.Instance.NotifyExit(this);
        }
    }
    // OnDrawGizmos는 게임 오브젝트가 선택되지 않아도 항상 호출됩니다
    private void OnDrawGizmos()
    {
        DrawGizmos();
    }
    
    // OnDrawGizmosSelected는 게임 오브젝트가 선택되었을 때만 호출됩니다
    private void OnDrawGizmosSelected()
    {
        DrawGizmos();
    }
    
    // 기즈모 그리기 로직을 별도의 메서드로 분리
    private void DrawGizmos()
    {
        if (!showGizmos)
            return;
            
        // 컴포넌트가 null인 경우 다시 가져옵니다 (에디터 모드에서 필요)
        if (childBoxCollider == null)
            childBoxCollider = GetComponentInChildren<BoxCollider>();
            
        if (myBoxCollider == null)
            myBoxCollider = GetComponent<BoxCollider>();
        
        // 자신의 Box Collider 그리기 (녹색)
        if (myBoxCollider != null)
        {
            Matrix4x4 originalMatrix = Gizmos.matrix;
            
            // 녹색 기즈모로 설정
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f); // 반투명 녹색
            
            // 현재 오브젝트의 변환 매트릭스를 적용
            Gizmos.matrix = transform.localToWorldMatrix;
            
            // 자신의 Box Collider의 위치와 크기를 사용하여 기즈모 그리기
            Gizmos.DrawWireCube(myBoxCollider.center, myBoxCollider.size);
            Gizmos.DrawCube(myBoxCollider.center, myBoxCollider.size);
            
            // 매트릭스 복원
            Gizmos.matrix = originalMatrix;
        }
        
        // 자식의 Box Collider 그리기 (파란색)
        if (childBoxCollider != null)
        {
            Matrix4x4 originalMatrix = Gizmos.matrix;
            
            // 파란색 기즈모로 설정
            Gizmos.color = new Color(0f, 0f, 1f, 0.3f); // 반투명 파란색
            
            // 자식 오브젝트의 변환 매트릭스를 적용
            Gizmos.matrix = childBoxCollider.transform.localToWorldMatrix;
            
            // 자식의 Box Collider의 위치와 크기를 사용하여 기즈모 그리기
            Gizmos.DrawWireCube(childBoxCollider.center, childBoxCollider.size);
            Gizmos.DrawCube(childBoxCollider.center, childBoxCollider.size);
            
            // 매트릭스 복원
            Gizmos.matrix = originalMatrix;
        }
    }
}