using System;
using UnityEngine;
using UnityEngine.UI;

public class Widget : MonoBehaviour
{
    private string widgetId;
    private RectTransform _rect;
    protected RectTransform rect => _rect ??= GetComponent<RectTransform>();
    
    // 매니저에 의해 설정되는 콜백
    private Action<string> managerOpenAction;
    private Action<string> managerCloseAction;
    private Action<string> managerDestroyAction;
    
    // 매니저 등록 여부 플래그
    private bool isManagerManaged = false;
    
    public void SetActions(Action<string> onOpen, Action<string> onClose, Action<string> onDestroy)
    {
        managerOpenAction = onOpen;
        managerCloseAction = onClose;
        managerDestroyAction = onDestroy;
        isManagerManaged = true;
    }
    
    public void SetWidgetId(string widgetId)
    {
        this.widgetId = widgetId;
    }
    
    public void Open()
    {
        if (isManagerManaged && managerOpenAction != null)
        {
            managerOpenAction(widgetId);
        }
        else
        {
            // 기본 동작 구현
            gameObject.SetActive(true);
        }
    }
    
    public virtual void Close()
    {
        if (isManagerManaged && managerCloseAction != null)
        {
            managerCloseAction(widgetId);
        }
        else
        {
            // 기본 동작 구현
            gameObject.SetActive(false);
        }
    }
    
    public void DestroyWidget()
    {
        if (isManagerManaged && managerDestroyAction != null)
        {
            managerDestroyAction(widgetId);
        }
        else
        {
            // 기본 동작 구현
            Destroy(gameObject);
        }
    }
    
    public string GetWidgetId()
    {
        return widgetId;
    }
    
    protected virtual void Invalidate(RectTransform rect)
    {
        LayoutRebuilder.MarkLayoutForRebuild(rect);
    }
}