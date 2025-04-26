using UnityEngine.UI;
using System;
using Cysharp.Threading.Tasks;

public static class ButtonExtensions
{
    public static void AddEvent(this Button button, Action action)
    {
        if (button == null)
        {
            throw new ArgumentNullException(nameof(button));
        }

        button.onClick.AddListener(() => action());
    }
    
    public static void AddAsyncEvent(this Button button, Func<UniTask> asyncAction)
    {
        if (button == null)
        {
            throw new ArgumentNullException(nameof(button));
        }

        button.onClick.AddListener(() => _ = asyncAction());
    }
}