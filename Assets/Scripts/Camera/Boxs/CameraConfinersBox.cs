using System;
using System.Collections.Generic;
using UnityEngine;

public class CameraConfinersBox : MonoBehaviour
{
    [SerializeField] private BoxCollider childBoxCollider; 
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private int priority = 0;     // 겹침 시 선택 기준 (높을수록 우선)
    private BoxCollider myBoxCollider;

    public bool IsPlayerInside { get; private set; }
    public BoxCollider ChildCollider => childBoxCollider;
    public int Priority => priority;
    
    public static readonly HashSet<CameraConfinersBox> All = new();

    private void OnEnable()
    {
        All.Add(this);
        myBoxCollider = GetComponent<BoxCollider>();
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Awake()
    {
        if (myBoxCollider == null)
            myBoxCollider = GetComponent<BoxCollider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        IsPlayerInside = true;

        // 🔴 이전: CameraManager.Instance.SetConfinerBox(childBoxCollider);
        // 🟢 변경: 매니저에게 "나 들어왔어"만 알림 (전환은 매니저가 결정/지연)
        CameraManager.Instance.NotifyEnter(this);
    }
    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // 텔포로 들어온 경우 Enter가 안 올 수 있으니 보정
        if (!IsPlayerInside)
        {
            IsPlayerInside = true;
            CameraManager.Instance.NotifyEnter(this); // 전환은 매니저가 결정
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        IsPlayerInside = false;

        CameraManager.Instance.NotifyExit(this);
    }

    // ----- 기즈모 부분은 기존 그대로 -----
    private void OnDrawGizmos() => DrawGizmos();
    private void OnDrawGizmosSelected() => DrawGizmos();
    private void DrawGizmos()
    {
        if (!showGizmos) return;
        if (childBoxCollider == null) childBoxCollider = GetComponentInChildren<BoxCollider>();
        if (myBoxCollider == null) myBoxCollider = GetComponent<BoxCollider>();

        if (myBoxCollider != null)
        {
            var originalMatrix = Gizmos.matrix;
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(myBoxCollider.center, myBoxCollider.size);
            Gizmos.DrawCube(myBoxCollider.center, myBoxCollider.size);
            Gizmos.matrix = originalMatrix;
        }

        if (childBoxCollider != null)
        {
            var originalMatrix = Gizmos.matrix;
            Gizmos.color = new Color(0f, 0f, 1f, 0.3f);
            Gizmos.matrix = childBoxCollider.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(childBoxCollider.center, childBoxCollider.size);
            Gizmos.DrawCube(childBoxCollider.center, childBoxCollider.size);
            Gizmos.matrix = originalMatrix;
        }
    }
}
