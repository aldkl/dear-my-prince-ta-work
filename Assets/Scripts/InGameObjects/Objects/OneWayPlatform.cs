using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 entryDirection = Vector3.up;
    [SerializeField] private bool localDirection = false;
    [SerializeField] private OneWayTriggerDetector triggerChild = null;
    [SerializeField] private float entryThreshold = 0.3f;

    private new BoxCollider collider = null;
    private bool allowPlayerToPass = false;
    private bool playerToPass = false;
    private Collider playerCollider = null;
    private List<Transform> objectsOnPlatform = new List<Transform>();
    [SerializeField] private string[] objectTags = { "Player", "MovableObject" };

// 원부모 저장용
    private readonly Dictionary<Transform, Transform> originalParents = new Dictionary<Transform, Transform>();

    private void Awake()
    {
        collider = GetComponent<BoxCollider>();
        collider.isTrigger = false;

        if (triggerChild != null)
        {
            triggerChild.SetupPlatform(this);
        }
        else
        {
            Debug.LogError("OneWayPlatform: Trigger child not assigned in inspector!");
        }
    }

    public void HandleTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !allowPlayerToPass)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            playerCollider = other;

            Vector3 approachDirection;
            if (rb.linearVelocity.magnitude > 0.1f)
            {
                approachDirection = -rb.linearVelocity.normalized;
            }
            else
            {
                approachDirection = (other.bounds.center - transform.position).normalized;
            }

            playerToPass = CheckShouldPassPlatform(approachDirection);

            if (ShouldManageObject(other.gameObject) && !playerToPass)
            {
                if (!objectsOnPlatform.Contains(other.transform))
                {
                    AddObjectToPlatform(other.transform);
                }
            }

            Physics.IgnoreCollision(collider, other, playerToPass);

            if (playerToPass)
                Debug.Log("플랫폼 통과 허용: " + other.name);
            else
                Debug.Log("플랫폼 충돌 활성화: " + other.name);
        }
    }

    public void HandleTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && other == playerCollider)
        {
            if (objectsOnPlatform.Contains(other.transform))
            {
                RemoveObjectFromPlatform(other.transform);
            }

            Physics.IgnoreCollision(collider, playerCollider, false);
            playerCollider = null;
            allowPlayerToPass = false;

            Debug.Log("플레이어 트리거 이탈, 충돌 복원: " + other.name);
        }

        if (allowPlayerToPass)
        {
            allowPlayerToPass = false;
            Debug.Log("플레이어!!!!");
        }
    }

    public void IgnorePlatformCollision(Collider other)
    {
        allowPlayerToPass = true;
        Physics.IgnoreCollision(collider, other, true);
        Debug.Log($"아래 점프 요청: 플랫폼 {gameObject.name}과 플레이어 간의 충돌 무시 설정");
    }

    private bool CheckShouldPassPlatform(Vector3 approachDirection)
    {
        Vector3 platformDirection = GetPlatformDirection();
        float dot = Vector3.Dot(platformDirection, approachDirection);

        Debug.DrawRay(transform.position, platformDirection * 2f, Color.green, 1f);
        Debug.DrawRay(transform.position, approachDirection * 2f, Color.red, 1f);

        return dot < -entryThreshold;
    }

    private Vector3 GetPlatformDirection()
    {
        if (localDirection)
        {
            return transform.TransformDirection(entryDirection.normalized);
        }

        return entryDirection.normalized;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 direction = localDirection
            ? transform.TransformDirection(entryDirection.normalized)
            : entryDirection.normalized;

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, direction * 2f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, -direction * 2f);
    }

    private void OnDestroy()
    {
        if (playerCollider != null)
        {
            Physics.IgnoreCollision(collider, playerCollider, false);
        }
    }

// 원부모 저장/복원 버전
    private void AddObjectToPlatform(Transform objectTransform)
    {
        if (!originalParents.ContainsKey(objectTransform))
        {
            originalParents[objectTransform] = objectTransform.parent;
        }

        objectTransform.SetParent(transform, true);

        if (!objectsOnPlatform.Contains(objectTransform))
            objectsOnPlatform.Add(objectTransform);

        Debug.Log($"{objectTransform.name}이(가) 플랫폼에 추가되었습니다.");
    }

    private void RemoveObjectFromPlatform(Transform objectTransform)
    {
        Transform originalParent = null;
        originalParents.TryGetValue(objectTransform, out originalParent);

        objectTransform.SetParent(originalParent, true);

        objectsOnPlatform.Remove(objectTransform);
        originalParents.Remove(objectTransform);

        Debug.Log($"{objectTransform.name}이(가) 플랫폼에서 제거되었습니다.");
    }

    private bool ShouldManageObject(GameObject obj)
    {
        if (obj.GetComponent<Rigidbody>() == null)
            return false;

        foreach (string tag in objectTags)
        {
            if (obj.CompareTag(tag))
            {
                return true;
            }
        }

        return false;
    }

// 외부에서 탑승자 강제 분리(원부모 복원)
    public void ForceDetach(Transform t)
    {
        if (t == null) return;

        if (objectsOnPlatform.Contains(t))
        {
            RemoveObjectFromPlatform(t);
        }
        else
        {
            if (t.parent == transform)
            {
                Transform originalParent = null;
                originalParents.TryGetValue(t, out originalParent);
                t.SetParent(originalParent, true);
                originalParents.Remove(t);
            }
        }
    }

    public void ForceDetachAll()
    {
        var copy = new List<Transform>(objectsOnPlatform);
        foreach (var t in copy)
        {
            RemoveObjectFromPlatform(t);
        }
    }
}