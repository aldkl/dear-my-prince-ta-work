using System;
using UnityEngine;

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

public event Action<GameObject, Game.Destructible.ICatchable> OnCatchStarted;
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
    inputHandler.OnCatchAttempt += TryToCatchObject;
    inputHandler.OnCatchCancel += CancelCatch;
    inputHandler.OnCatchRelease += ReleaseObject;

    manager.OnCatchStarted += HandleCatchStarted;
    manager.OnCatchEnded += HandleCatchEnded;
}

private void OnDisable()
{
    inputHandler.OnCatchAttempt -= TryToCatchObject;
    inputHandler.OnCatchCancel -= CancelCatch;
    inputHandler.OnCatchRelease -= ReleaseObject;

    manager.OnCatchStarted -= HandleCatchStarted;
    manager.OnCatchEnded -= HandleCatchEnded;
}

private void TryToCatchObject(Vector3 screenPos)
{
    Ray ray = Camera.main.ScreenPointToRay(screenPos);
    RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, catchableLayerMask);

    foreach (RaycastHit hit in hits)
    {
        var catchable = hit.collider.GetComponent<Game.Destructible.ICatchable>();
        if (catchable != null && catchable.CanCatch)
        {
            if (CatchGaugeManager.Instance.UseStack())
            {
                manager.StartCatch(catchable);

                // 피드백
                //supporterInstance.SetActive(true);
                FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch/SFX_PC_Catch_Start", FMODPlus.AudioType.SFX, transform.position);
                return;
            }
        }
    }
}

private void LateUpdate()
{
    var obj = manager.CurrentCaughtObject;
    if (obj == null) return;

    // 서포터 표시물 업데이트
    var comp = obj as Component;
    if (comp == null) return;

    Vector3 mousePos = inputHandler.GetMousePosition();
    var cam = Camera.main;

    //supporterInstance.transform.position = comp.transform.position;
    //supporterInstance.transform.LookAt(mousePos);

    // 필요시 y 보정(렌더 높이)
    var screenPos = cam.WorldToScreenPoint(comp.transform.position);
    Vector3 mouseWorldPos = cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, screenPos.z));
    mouseWorldPos.y -= rendererHalfHeight;
}

private void CancelCatch()
{
    manager.EndCatch(false);
}

private void ReleaseObject()
{
    if (manager.CurrentCaughtObject == null)
        return;

    manager.EndCatch(true);
}

public Vector3 CalculateThrowVelocity(Vector3 collisionPos)
{
    float distanceZ = Mathf.Abs(Camera.main.transform.position.z - collisionPos.z);
    return inputHandler.GetMouseVelocityInWorldSpace(Camera.main, distanceZ);
}

private async void HandleCatchStarted(GameObject catcher, Game.Destructible.ICatchable obj)
{
    Cursor.visible = false;

    //var comp = obj as Component;
    //if (comp != null)
    //{
    //    await ParticleManager.Instance.PlayParticleAsync(
    //        "catch_charge",
    //        Vector3.zero,
    //        parent: comp.transform,
    //        scale: new Vector3(0.5f, 0.5f, 0.5f)
    //    );
    //}

    OnCatchStarted?.Invoke(catcher, obj);
}

private async void HandleCatchEnded()
{
    Cursor.visible = true;
    Cursor.SetCursor(cursorTex, Vector2.zero, CursorMode.Auto);
    supporterInstance.SetActive(false);

    var screenPosition = Input.mousePosition;
    screenPosition.z = 3f;
    Vector3 worldPosition = Camera.main.ScreenToWorldPoint(screenPosition);

    await ParticleManager.Instance.PlayParticleAsync(
        "catch_discharge",
        worldPosition,
        scale: new Vector3(0.5f, 0.5f, 0.5f)
    );

    OnCatchEnded?.Invoke();
}
}