using UnityEngine;

public class BreakWall : MonoBehaviour
{
    [SerializeField] private int BreakHP = 3;

    public void HitBreakWall()
    {
        Debug.Log("HitBreakWall!!");
        BreakHP--;

        if (BreakHP <= 0)
        {
            Destroy(this.gameObject);
        }
    }
    
    
    
}