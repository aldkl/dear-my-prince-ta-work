using UnityEngine;

public class EndFloor : MonoBehaviour
{


    private BoxCollider boxCollider;
    private void OnTriggerEnter(Collider collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        

        GameSaveManager.Instance.SpawnPlayerAtLastSpawner();
    }
    
}
