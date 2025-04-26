using UnityEngine;

public class PickableObj : MonoBehaviour, IPickable
{
    public virtual bool Picked()
    {
        gameObject.SetActive(false);
        return true;
    }
}
