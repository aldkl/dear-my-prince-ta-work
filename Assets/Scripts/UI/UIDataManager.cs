using UnityEngine;

public class UIDataManager : MonoBehaviourSingleton<UIDataManager>
{
    private IDataRepository<UIData> _uiRepo;
    private IDataRepository<UIData> uiRepo => _uiRepo ??= DataManager.Instance.GetRepository<UIData>();

    public UIData FindItemDataById(string key)
    {
        var data = uiRepo.FindById(e=> e.Id, key);
        return data;
    }

    public override async void Init()
    {
        var data = FindItemDataById("NormalCursor");
        var cursorTex = await DataManager.Instance.GetLoader().LoadAsync<Texture2D>(data.GetPath());
        Cursor.SetCursor(cursorTex, Vector2.zero, CursorMode.Auto);
    }
}
