using Cysharp.Threading.Tasks;
using System.Runtime.CompilerServices;
using UnityEngine;

public class TPObject : MonoBehaviour
{
    [SerializeField] private Vector3 TPPosition;
    private GameObject TargetGameOBject;
    private bool CanTP = false;
    private bool Tping = false;

    [SerializeField]  InteractionObject interactionObject;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        interactionObject.onClicked = TpStart;
    }

    // Update is called once per frame
    void Update()
    {

    }
    private void OnTriggerEnter(Collider other)
    {
        GameObject otherobject= other.gameObject;
        if (otherobject.tag == "Player") {
            TargetGameOBject= otherobject;
            CanTP = true;
        }
    }
    private void OnTriggerExit(Collider other)
    {
        GameObject otherobject = other.gameObject;
        if (otherobject.tag == "Player")
        {
            if (Tping == true) return;
            TargetGameOBject = null;
            CanTP = false;
        }
    }


    private void PlayerTP() {
        TargetGameOBject.transform.position = TPPosition;
        TargetGameOBject = null;
        CanTP = false;
        CameraManager.Instance.SetConfinerBox(null);
        //FogLightManager.Instance.RebindAfterTeleport(TargetGameOBject.transform);
        
        Invoke("TPEnd", 3.0f);
    }
    private void TPEnd()
    {
        Tping = false;
        MonsterPoolManager.Instance.MonsterAllStopPlay(true);
        MonsterPoolManager.Instance.PlayerStopPlay(true);
    }

    private void TpStart() {
        if (TargetGameOBject == null|| Tping) return;
        FadeSystem.FadeOutIn(1f, 2f, 1f).Forget();
        MonsterPoolManager.Instance.MonsterAllStopPlay(false);
        MonsterPoolManager.Instance.PlayerStopPlay(false);
        Tping = true;
        Invoke("PlayerTP", 1.0f);
 
    }

}
