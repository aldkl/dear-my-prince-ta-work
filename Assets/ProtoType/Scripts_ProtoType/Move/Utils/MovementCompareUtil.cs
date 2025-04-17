using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[System.Serializable]
public class MovementCompareUtil
{
    [SerializeField] private Vector2 m_XY2DBoxSize;
    [SerializeField] private Vector2 m_XY2DBoxOffset;
    [SerializeField] private Player CurrentOwner;
    [SerializeField] private LayerMask m_LayerMask;

    public void Initialize(Player owner, Vector2 BoxSize, Vector2 BoxOffset)
    {
        this.CurrentOwner = owner;
        this.m_XY2DBoxSize = BoxSize;
        this.m_XY2DBoxOffset = BoxOffset;
    }
    
    public void DrawGizmosEmpressed()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(this.CurrentOwner.transform.position + new Vector3(this.m_XY2DBoxOffset.x, this.m_XY2DBoxOffset.y, 0.5f), this.m_XY2DBoxSize);
    }
    
    public bool isCanMove()
    {
        Collider[] colls = Physics.OverlapBox(
            this.CurrentOwner.transform.position + new Vector3(this.m_XY2DBoxOffset.x, this.m_XY2DBoxOffset.y, 0.5f),
            m_XY2DBoxSize / 2f, Quaternion.identity, m_LayerMask);
        
        return colls.Length < 1;
    }
}
