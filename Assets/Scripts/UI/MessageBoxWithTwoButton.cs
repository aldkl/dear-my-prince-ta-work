using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public struct MessageBoxWithTwoButtonCtx
{
    public string titleKey;
    public string messageKey;
    public string leftButtonKey;
    public string rightButtonKey;
    public Action leftCallback;
    public Action rightCallback;
}
public class MessageBoxWithTwoButton : Widget
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private TextMeshProUGUI leftButtonText;
    [SerializeField] private TextMeshProUGUI rightButtonText;

    private Action onLeftButtonClick;
    private Action onRightButtonClick;

    private void Awake()
    {
        leftButton.onClick.AddListener(OnLeftButtonClicked);
        rightButton.onClick.AddListener(OnRightButtonClicked);
    }

    public void Set(MessageBoxWithTwoButtonCtx ctx)
    {
        SetTitle(ctx.titleKey);
        SetMessage(ctx.messageKey);
        SetButtons(ctx.leftButtonKey, ctx.rightButtonKey, ctx.leftCallback, ctx.rightCallback);
        Invalidate(rect);
    }

    private void SetTitle(string key)
    {
        var content = UILocalStringManager.Instance.FindById(key);
        titleText.text = content;
    }
    
    private void SetMessage(string key)
    {
        var content = UILocalStringManager.Instance.FindById(key);
        messageText.text = content;
    }

    private void SetButtons(string leftKey, string rightKey, Action leftCallback, Action rightCallback)
    {
        var leftContent = UILocalStringManager.Instance.FindById(leftKey);
        var rightContent = UILocalStringManager.Instance.FindById(rightKey);
        leftButtonText.text = leftContent;
        rightButtonText.text = rightContent;
        onLeftButtonClick = leftCallback;
        onRightButtonClick = rightCallback;
    }

    private void OnLeftButtonClicked()
    {
        onLeftButtonClick?.Invoke();
        Close();
    }

    private void OnRightButtonClicked()
    {
        onRightButtonClick?.Invoke();
        Close();
    }

    public override void Close()
    {
        base.Close();
    }

    private void OnDestroy()
    {
        leftButton.onClick.RemoveAllListeners();
        rightButton.onClick.RemoveAllListeners();
    }
}