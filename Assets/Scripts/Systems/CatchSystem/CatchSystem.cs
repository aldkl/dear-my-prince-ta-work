using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CatchSystem : MonoBehaviourSingleton<CatchSystem>
{
    [SerializeField] private LayerMask catchableLayerMask;
    
    private CatchInputHandler inputHandler;
    private CatchManager manager;
    private CatchInteractionHandler interactionHandler;
    private Texture2D cursorTex;

    public GameObject SupporterPrefab;
    private GameObject supporterInstance;
    private float rendererHalfHeight;
    public event Action OnCatchStarted;
    public event Action OnCatchEnded;
    
    private async void Awake()
    {
        var data = UIDataManager.Instance.FindItemDataById("NormalCursor");
        cursorTex = await DataManager.Instance.GetLoader().LoadAsync<Texture2D>(data.GetPath());
        inputHandler = GetComponent<CatchInputHandler>();
        manager = GetComponent<CatchManager>();
        interactionHandler = GetComponent<CatchInteractionHandler>();
        
        supporterInstance = Instantiate(SupporterPrefab);
        var supporterRenderer = supporterInstance.GetComponentInChildren<Renderer>();
        if (supporterRenderer != null)
        {
            Bounds bounds = supporterRenderer.bounds;
            rendererHalfHeight = bounds.size.y * 0.5f;
        }
        supporterInstance.SetActive(false);
        if (inputHandler == null || manager == null || interactionHandler == null)
        {
            Debug.LogError("Required components missing on CatchSystem!");
        }
    }
    
    private void OnEnable()
    {
        inputHandler.OnCatchAttempt += TryToCatchMonster;
        inputHandler.OnCatchCancel += CancelCatch;
        inputHandler.OnCatchRelease += ReleaseMonster;
        
        manager.OnCatchStarted += HandleCatchStarted;
        manager.OnCatchEnded += HandleCatchEnded;
    }
    
    private void OnDisable()
    {
        inputHandler.OnCatchAttempt -= TryToCatchMonster;
        inputHandler.OnCatchCancel -= CancelCatch;
        inputHandler.OnCatchRelease -= ReleaseMonster;
        
        manager.OnCatchStarted -= HandleCatchStarted;
        manager.OnCatchEnded -= HandleCatchEnded;
    }
    
    private void TryToCatchMonster(Vector3 screenPos)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, catchableLayerMask);
   
        foreach (RaycastHit hit in hits)
        {
            CatchableMonster monster = hit.collider.GetComponent<CatchableMonster>();
            if (monster != null && monster.CanBeCaught())
            {
                if (CatchGaugeManager.Instance.UseStack())
                {
                    manager.StartCatch(monster);
                    monster.GetRigidbody().collisionDetectionMode = CollisionDetectionMode.Continuous;
                    supporterInstance.SetActive(true);
                    FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch", FMODPlus.AudioType.SFX, transform.position);
                    return; // 첫 번째로 찾은 유효한 몬스터에서 종료
                }
            }
        }
    }
    void LateUpdate()
    {
        if (!manager.CurrentCaughtMonster)
            return;

        Vector3 mousePos = inputHandler.GetMousePosition();
        var cam = Camera.main;
        Vector3 mouseWorldPos = cam.ScreenToWorldPoint(new Vector3(
            mousePos.x,
            mousePos.y,
            cam.WorldToScreenPoint(manager.CurrentCaughtMonster.transform.position).z
        ));
        supporterInstance.transform.LookAt(mousePos);

        // 캐싱된 값 사용
        mouseWorldPos.y -= rendererHalfHeight;

        mousePos.z = supporterInstance.transform.position.z - cam.transform.position.z;
        supporterInstance.transform.position = manager.CurrentCaughtMonster.transform.position;
    }
    
    private void CancelCatch()
    {
        manager.EndCatch(false);
    }

    private void ReleaseMonster()
    {
        if (!manager.CurrentCaughtMonster)
            return;

        manager.EndCatch(true);
    }

    public Vector3 CalculateThrowVelocity(Vector3 collisionPos)
    {
        float distanceZ = Mathf.Abs(Camera.main.transform.position.z - collisionPos.z);
        return inputHandler.GetMouseVelocityInWorldSpace(Camera.main, distanceZ);
    }

    private async void HandleCatchStarted(CatchableMonster monster)
    {
        // 마우스 커서 숨기기
        Cursor.visible = false;
        await ParticleManager.Instance.PlayParticleAsync("catch_charge", Vector3.zero, parent:monster.transform, scale:new Vector3(0.5f,0.5f,0.5f));
        OnCatchStarted?.Invoke();
    }
    
    private async void HandleCatchEnded()
    {
        // 마우스 커서 다시 표시
        Cursor.visible = true;
        Cursor.SetCursor(cursorTex, Vector2.zero, CursorMode.Auto);
        supporterInstance.SetActive(false);

        var screenPosition = Input.mousePosition;
        screenPosition.z = 3f; // 카메라로부터 3 유닛 떨어진 위치
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(screenPosition);
        await ParticleManager.Instance.PlayParticleAsync("catch_discharge", worldPosition, scale:new Vector3(0.5f,0.5f,0.5f));
        OnCatchEnded?.Invoke();
    }
}
