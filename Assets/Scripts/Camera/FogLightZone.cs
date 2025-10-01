using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FogLightZone : MonoBehaviour
{
    public static readonly HashSet<FogLightZone> All = new();

    [SerializeField] private FogLightSettingsSO settings;
    [SerializeField] private int priority = 0;     // 겹침 시 선택 기준(높을수록 우선)
    [SerializeField] private bool showGizmos = true;

    public FogLightSettingsSO Settings => settings;
    public int Priority => priority;
    public Collider Region { get; private set; }

    private bool _inside;

    private void OnEnable()
    {
        All.Add(this);
        Region = GetComponent<Collider>();
        if (Region != null) Region.isTrigger = true; // 반드시 트리거
    }

    private void OnDisable()
    {
        All.Remove(this);
        if (_inside)
        {
            _inside = false;
            if (FogLightManager.Instance != null) FogLightManager.Instance.NotifyExit(this);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (_inside) return;

        _inside = true;
        FogLightManager.Instance?.NotifyEnter(this);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        // 텔포로 들어오면 Enter가 안 올 수 있으니 보정
        if (!_inside)
        {
            _inside = true;
            FogLightManager.Instance?.NotifyEnter(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (!_inside) return;

        _inside = false;
        FogLightManager.Instance?.NotifyExit(this);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        var col = GetComponent<Collider>();
        if (col == null) return;

        var c = Color.cyan; c.a = 0.15f;
        Gizmos.color = c;
        var m = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        if (col is BoxCollider box)
        {
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else
        {
            // 간단 표시 (원형 등 다른 콜라이더 대응)
            Gizmos.DrawWireSphere(Vector3.zero, 1f);
        }
        Gizmos.matrix = m;
    }
}
