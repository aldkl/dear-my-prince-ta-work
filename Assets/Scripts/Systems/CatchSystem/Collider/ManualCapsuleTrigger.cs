using System.Collections.Generic;
using UnityEngine;
using System;

// Ʈ���� ��ȣ�ۿ� Ÿ���� ��Ÿ���� ������
public enum TriggerInteractionType
{
    // ������ �ٸ� Ʈ���Ÿ� Ȱ��ȭ(Enter)�߰ų� ��Ȱ��ȭ(Exit)���� ��
    Sender,
    // ������ Ʈ���Ű� �ٸ� ������Ʈ�� ���� Ȱ��ȭ(Enter)�ǰų� ��Ȱ��ȭ(Exit)�Ǿ��� ��
    Receiver
}

public interface IManualTriggerReceiver
{
    void OnManualTriggerEnter(Collider other, TriggerInteractionType interactionType);
    void OnManualTriggerExit(Collider other, TriggerInteractionType interactionType);
}

public class ManualCapsuleTrigger : MonoBehaviour
{
    public bool isEnabled = true;
    [Tooltip("�̺�Ʈ�� �ڽ��� IManualTriggerReceiver ������Ʈ�鿡�Ե� ������ ����")]
    public bool notifySelf = true;

    private CapsuleCollider capsuleCollider;
    private readonly List<Collider> collidersInTrigger = new List<Collider>();
    private readonly List<Collider> collidersToAdd = new List<Collider>();
    private readonly List<Collider> collidersToRemove = new List<Collider>();
    private IManualTriggerReceiver[] selfReceivers;

    private void Awake()
    {
        capsuleCollider = GetComponent<CapsuleCollider>();

        if (capsuleCollider == null)
        {
            Debug.LogError("ManualCapsuleTrigger requires a CapsuleCollider component");
            enabled = false;
        }

        selfReceivers = GetComponents<IManualTriggerReceiver>();
    }

    private void FixedUpdate()
    {
        if (!isEnabled) return;

        CheckForTriggers();
        ProcessTriggerChanges();
    }

    private void CheckForTriggers()
    {
        collidersToAdd.Clear();
        collidersToRemove.Clear();

        Vector3 center = transform.TransformPoint(capsuleCollider.center);
        float radius = capsuleCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        float halfHeight = capsuleCollider.height * 0.5f * transform.lossyScale.y;

        Vector3 point1, point2;
        GetCapsulePoints(center, transform.up, halfHeight, out point1, out point2);

        Collider[] hits = Physics.OverlapCapsule(point1, point2, radius);

        HashSet<Collider> currentColliders = new HashSet<Collider>(hits);

        foreach (Collider hit in hits)
        {
            if (hit != capsuleCollider && !collidersInTrigger.Contains(hit))
            {
                collidersToAdd.Add(hit);
            }
        }

        foreach (Collider existingCollider in collidersInTrigger)
        {
            if (!currentColliders.Contains(existingCollider))
            {
                collidersToRemove.Add(existingCollider);
            }
        }
    }

    private void ProcessTriggerChanges()
    {
        foreach (Collider collider in collidersToAdd)
        {
            collidersInTrigger.Add(collider);

            if (collider.gameObject.activeInHierarchy)
            {
                // �浹�� ������Ʈ�� �̺�Ʈ ���� (�ش� ������Ʈ�� Receiver)
                NotifyTargetReceivers(collider.gameObject, true);

                // �ڽſ��Ե� �̺�Ʈ ���� (������ ���) (�ڽ��� Sender)
                if (notifySelf)
                {
                    NotifySelfReceivers(collider, true);
                }
            }
        }

        foreach (Collider collider in collidersToRemove)
        {
            collidersInTrigger.Remove(collider);
            if (!collider)
                return;
            if (collider.gameObject.activeInHierarchy)
            {
                // �浹�� ������Ʈ�� �̺�Ʈ ���� (�ش� ������Ʈ�� Receiver)
                NotifyTargetReceivers(collider.gameObject, false);

                // �ڽſ��Ե� �̺�Ʈ ���� (������ ���) (�ڽ��� Sender)
                if (notifySelf)
                {
                    NotifySelfReceivers(collider, false);
                }
            }
        }
    }

    private void NotifyTargetReceivers(GameObject target, bool isEnter)
    {
        IManualTriggerReceiver[] receivers = target.GetComponents<IManualTriggerReceiver>();

        foreach (var receiver in receivers)
        {
            if (isEnter)
            {
                receiver.OnManualTriggerEnter(capsuleCollider, TriggerInteractionType.Receiver);
            }
            else
            {
                receiver.OnManualTriggerExit(capsuleCollider, TriggerInteractionType.Receiver);
            }
        }
    }

    private void NotifySelfReceivers(Collider other, bool isEnter)
    {
        foreach (var receiver in selfReceivers)
        {
            if (isEnter)
            {
                receiver.OnManualTriggerEnter(other, TriggerInteractionType.Sender);
            }
            else
            {
                receiver.OnManualTriggerExit(other, TriggerInteractionType.Sender);
            }
        }
    }

    private void GetCapsulePoints(Vector3 center, Vector3 direction, float halfHeight, out Vector3 point1, out Vector3 point2)
    {
        direction.Normalize();
        point1 = center + direction * (halfHeight - capsuleCollider.radius);
        point2 = center - direction * (halfHeight - capsuleCollider.radius);
    }

    public void SetEnabled(bool enabled)
    {
        if (!isEnabled && enabled)
        {
            isEnabled = true;
        }
        else if (isEnabled && !enabled)
        {
            isEnabled = false;

            foreach (Collider collider in collidersInTrigger)
            {
                if (collider.gameObject.activeInHierarchy)
                {
                    // �浹�� ������Ʈ�� �̺�Ʈ ���� (�ش� ������Ʈ�� Receiver)
                    NotifyTargetReceivers(collider.gameObject, false);

                    // �ڽſ��Ե� �̺�Ʈ ���� (������ ���) (�ڽ��� Sender)
                    if (notifySelf)
                    {
                        NotifySelfReceivers(collider, false);
                    }
                }
            }

            collidersInTrigger.Clear();
        }
    }

    public List<Collider> GetCollidersInTrigger()
    {
        return new List<Collider>(collidersInTrigger);
    }
}