using System;
using LogSystem;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
[RequireComponent(typeof(Image))]
public class TabWidget : Widget
{
    public Action<Widget> selectEvent;
    public Widget targetWidget;
    private void Awake()
    {
        var button = GetComponent<Button>();
        button.AddEvent(OnSelect);
    }

    private void OnSelect()
    {
        selectEvent?.Invoke(targetWidget);
    }

    public string GetTargetWidgetId()
    {
        if (!targetWidget)
        {
            DevLog.LogError("targetWidget is null");
            return string.Empty;
        }

        return targetWidget.GetWidgetId();
    }
}
