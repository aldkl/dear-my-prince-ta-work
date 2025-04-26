using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;
using UnityEngine.UI;

public class WidgetManager :  MonoBehaviourSingleton<WidgetManager>
{
    private GameObject uiRoot;
    private Dictionary<string, Widget> uiWidgets;
    private string currentId;
    private IDataLoader dataLoader;
    private IDataRepository<UIData> _UIRepository;
    private IDataRepository<UIData> UIRepository => _UIRepository ??= DataManager.Instance.GetRepository<UIData>();

    private void InitUIRoot()
    {
        uiRoot = new GameObject("UIRoot");
        uiRoot.AddComponent<RectTransform>();
        var canvas = uiRoot.AddComponent<Canvas>();
         canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiRoot.AddComponent<GraphicRaycaster>();
        var scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0f; 
        DontDestroyOnLoad(uiRoot);
    }
    public override void Init()
    {
        uiWidgets = new Dictionary<string, Widget>();
        dataLoader = DataManager.Instance.GetLoader();
        InitUIRoot();
    }

    public string GetWidgetId()
    {
        return currentId;
    }
    public void AddWidget(string widgetId, Widget widget)
    {
        if (!uiWidgets.ContainsKey(widgetId))
        {
            uiWidgets.Add(widgetId, widget);
        }
    }

    public void DisableWidget(string widgetId)
    {
        if (uiWidgets.ContainsKey(widgetId))
        {
            uiWidgets[widgetId].gameObject.SetActive(false);
        }
        else
        {
            DevLog.LogError($"{widgetId} UI is not in dictionary");
        }
    }
    public void EnableWidget(string widgetId)
    {
        if (uiWidgets.ContainsKey(widgetId))
        {
            uiWidgets[widgetId].gameObject.SetActive(true);
        }
        else
        {
            DevLog.LogError($"{widgetId} UI is not in dictionary");
        }
    }
    public void RemoveWidget(string widgetId)
    {
        if (uiWidgets.TryGetValue(widgetId, out Widget widget))
        {
            Destroy(widget);
            uiWidgets.Remove(widgetId);
        }
        else
        {
            DevLog.LogError($"{widgetId} UI is not in dictionary");
        }
    }

    // 이 메소드는 특정 UI 위젯을 반환합니다.
    public bool TryGetWidget(string widgetId, out Widget widget)
    {
        if (uiWidgets.TryGetValue(widgetId, out Widget value))
        {
            widget = value;
            return true;
        }
        else
        {
            DevLog.LogError($"{widgetId} UI is not in dictionary");
            widget = null;
            return false;
        }
    }

    public void CleanUp()
    {
        foreach (var widget in uiWidgets.Values)
        {
            Destroy(widget);
        }
        uiWidgets.Clear();
        Destroy(uiRoot);
    }

    public bool Contains(string widgetId)
    {
        return uiWidgets.ContainsKey(widgetId);
    }

    public async UniTask<T> GetWidgetAsync<T>(string id) where T: Widget
    {
        if (uiWidgets.TryGetValue(id, out Widget cachedWidget))
            return (T)cachedWidget;
        
        var uiData = UIRepository.FindById(c => c.Id, id);
        var loadedUI = await dataLoader.LoadAsync<GameObject>(uiData.Path);
        var instanceUI = Instantiate(loadedUI, uiRoot.transform);
        
        var widget = instanceUI.GetComponentInChildren<T>();
        widget.gameObject.SetActive(false);
        widget.SetActions(EnableWidget, DisableWidget, RemoveWidget);
        widget.SetWidgetId(id);
        AddWidget(id, widget);
        return widget;
    }
    public void Dispose()
    {
        CleanUp();
    }
}
[Serializable]
public class UIData: ILoadableResource
{
    public string Id { get; set; }
    public string Path { get; set; }
    public bool IsLoadOnStartup { get; set; }
    public string GetPath()
    {
        return Path;
    }
}
[Serializable]
public class UIStringData
{
    public string Category {get;set;}
    public string Key {get;set;}
    public string Content {get;set;}
}