using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class MainUIWidget : Widget
{
    [SerializeField] Button startBtn;
    [SerializeField] TextMeshProUGUI startBtnTxt;
    [SerializeField] Button optionBtn;
    [SerializeField] TextMeshProUGUI optionBtnTxt;
    [SerializeField] Button endBtn;
    [SerializeField] TextMeshProUGUI endBtnTxt;

    public void Awake()
    {
        startBtn.AddEvent(OnStartBtnClicked);
        optionBtn.AddEvent(OnOptionBtnClicked);
        endBtn.AddEvent(OnEndBtnClicked);
        startBtnTxt.text = UILocalStringManager.Instance.FindById("StartGame");
        optionBtnTxt.text = UILocalStringManager.Instance.FindById("Option");
        endBtnTxt.text = UILocalStringManager.Instance.FindById("EndGame");
    }

    public void OnStartBtnClicked()
    {
        SceneController.Instance.LoadSceneAsync("TestBulidScene").Forget();
    }
    
    public void OnOptionBtnClicked()
    {
        
    }
    
    public async void OnEndBtnClicked()
    {
        var messageBox = await WidgetManager.Instance.GetWidgetAsync<MessageBoxWithTwoButton>("MessageWith2Button");
        var ctx = new MessageBoxWithTwoButtonCtx()
        {
            titleKey = "ConfirmEndTitle",
            messageKey = "ConfirmEndMessage",
            leftButtonKey = "Confirm",
            rightButtonKey = "Cancel",
            leftCallback = OnGameEnd,
            rightCallback = messageBox.Close
        };
        messageBox.Set(ctx);
        messageBox.Show(true);
    }

    public void OnGameEnd()
    {
        #if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        #else
        Application.Quit
        #endif
    }
}
