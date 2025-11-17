using Cysharp.Threading.Tasks;
using UnityEngine;

public class SceneTeleportObject : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private bool _IsTeleporting = false;
    [SerializeField] private string NextSceneName;
    [SerializeField] private FMODManager.BGMTYPE NextSceneBgm;
    Collider myCollider;

    void Start()
    {
        myCollider =  GetComponent<Collider>();
    }

    public void BoxOn()
    {
        gameObject.SetActive(true);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (_IsTeleporting) return;

        var player = BattleController.Instance.ReGetPlayer();
        if (player == null) return;
        
        GameObject CrushObject = other.gameObject;
        if (player.gameObject == CrushObject) {
            SceneTeleportStart();
        }
    }

    private async UniTask SceneLoadStart()
    {
        await SceneController.Instance.LoadSceneAsync(NextSceneName);
        
        FadeSystem.FadeIn(1.0f).Forget();
        if(NextSceneBgm != FMODManager.BGMTYPE.NON)FMODManager.Instance.SetCurrentBGM(NextSceneBgm);
        FMODManager.Instance.Play(FMODPlus.AudioType.BGM);
    }

    private void SceneTeleportStart() {
        //todo ���̵��ξƿ� ����
        FadeSystem.FadeOut(2.0f).Forget();
        FMODManager.Instance.Stop(FMODPlus.AudioType.BGM);
        _IsTeleporting = true;
        BattleController.Instance.SetPlayerBackUpData();
        DelayUtils.DelaySeconds(2.0f, () => SceneLoadStart().Forget()).Forget();
    }
    // Update is called once per frame
}
