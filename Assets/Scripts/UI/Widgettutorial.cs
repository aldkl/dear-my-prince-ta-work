using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections.Generic;
using Unity.VisualScripting;
using LogSystem;
using System.IO;
using Unity.AppUI.Core;

public class Widgettutorial : Widget
{
    enum UiType {
        NONE,
        ONE,
        TWO
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("��ư")]
    [Tooltip("���� ��ư")][SerializeField] private Button Next;
    [Tooltip("���� ��ư")][SerializeField] private Button Before;
    [Tooltip("������ ��ư")][SerializeField] private Button Exit;


    [Header("Ʃ�丮�� ��ü �ֱ�")]
    [Tooltip("�ؽ�Ʈ�� �� ��ü")][SerializeField] private TextMeshProUGUI explanation;
    [SerializeField]private VideoPlayer Videoplayer;
    [SerializeField]private RectTransform RoseCenter;
    [SerializeField]private Image IconImage;


   [SerializeField]private TextMeshProUGUI IconText;

    private List<VideoClip> VideoClips = new List<VideoClip>();
    private List<string> VideoIdList = new List<string>();
    private List<string> ContentList = new List<string>();
    private List<Image> PageCountImage = new List<Image>();
    private List<Sprite> IconImageSprites = new List<Sprite>();
    private List<string> iconTextContents = new List<string>();

    private int currentPage = 0;
    private int MaxPage     = 0;
   
    private Sprite CurrentRose;
    private Sprite Rose;


    
    [SerializeField] private RawImage Videoimage;




    private float beforeTimeScale = 1.0f;
    private UiType TutorialUIType = UiType.ONE;

    private void Awake()
    {
        CurrentRose = Resources.Load<Sprite>("UI/ui_rose stage 1");
        Rose = Resources.Load<Sprite>("UI/Tutorial/Rose/CurrentPage");

    }

    void Start()
    {
        Next.AddEvent(NextPage);
        Before.AddEvent(BeforePage);
        Exit.AddEvent(Close);
      }

    // Update is called once per frame
    void Update()
    {

    }


    public void SetVideo()
    {
        //VideoClip changeClip = VideoDataManager.Instance.GetVideoClip("1");
        //if (changeClip != null)
        //{
        //    Videoplayer.clip = changeClip;
        //    LastVideoId = "1";
        //}
    }

    public void SetTutorial(int page,string[] clip_id, string[] content,string[] iconid, string[] iconcontent)
    {
        VideoClips.Clear();
        VideoIdList.Clear();
        ContentList.Clear();
        IconImageSprites.Clear();
        iconTextContents.Clear();


        MaxPage = page;

        for (int i = 0; i < iconid.Length; i++)
        {
            if (IconImage != null)
            {
                IconImage.color = new Color(0, 0, 0, 0);
                string path = Path.ChangeExtension(iconid[i], null);
                var loadSprite = Resources.Load<Sprite>(path);
                IconImageSprites.Add(loadSprite);
            }
        }
        for (int i = 0; i < iconcontent.Length; i++) {
            iconTextContents.Add(iconcontent[i]);
        }

        for (int i = 0; i < PageCountImage.Count; i++) {
            if (i < page) PageCountImage[i].enabled = true;
            else PageCountImage[i].enabled = false;
        }

        while (page > PageCountImage.Count) {
            GameObject inputPageObject = new GameObject();
            inputPageObject.transform.parent = RoseCenter;
            inputPageObject.SetActive(true);
            var pageImage = inputPageObject.AddComponent<Image>();
            pageImage.sprite = Rose;
            pageImage.SetNativeSize();
            pageImage.sprite = Rose;
            pageImage.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            PageCountImage.Add(pageImage);
        }

        for (int i = 0; i < PageCountImage.Count; i++) { 
            var pageimage = PageCountImage[i];
            pageimage.rectTransform.anchoredPosition = new Vector2(50 + pageimage.rectTransform.rect.width, 0) * (i - (page / 2));
        }


        for (int i = 0; i < clip_id.Length; i++)
            VideoIdList.Add(clip_id[i]);

        foreach (var id in VideoIdList){
            VideoClip changeClip = VideoDataManager.Instance.GetVideoClip(id);
            if (changeClip != null)
                VideoClips.Add(changeClip);
            else VideoClips.Add(null);
        }


        for (int i = 0; i < page; i++) { 
            if(i < content.Length)ContentList.Add(content[i]);
            else ContentList.Add("");
            if (VideoClips.Count <= i) VideoClips.Add(null);
            if (IconImageSprites.Count <= i) IconImageSprites.Add(null);
            if (iconTextContents.Count <= 0) iconTextContents.Add("");
        }

    }

    public override void Open()
    {
        base.Open();

        currentPage = 0;
        if (VideoClips.Count != 0) Videoplayer.clip = VideoClips[0];
        if (ContentList.Count != 0) explanation.text = ContentList[0];
        beforeTimeScale = Time.timeScale;
        if (PageCountImage.Count != 0)
        {
            PageCountImage[currentPage].sprite = CurrentRose;
            PageCountImage[currentPage].enabled = true;
            IconImage.sprite = IconImageSprites[currentPage];
            if (IconImage.sprite != null) IconImage.color = new Color(1, 1, 1, 1);
            else IconImage.color = new Color(0, 0, 0, 0);
            IconText.text = iconTextContents[currentPage];
        }

        var beforeImage = Before.GetComponentInChildren<Image>();
        if (beforeImage) beforeImage.color = new Color(0, 0, 0, 0);
        if (MaxPage == 1)
        {
            var NextPage = Next.GetComponentInChildren<Image>();
            if (NextPage) NextPage.color = new Color(0, 0, 0, 0);
        }
        else if(MaxPage > 1){
            var NextPage = Next.GetComponentInChildren<Image>();
            if (NextPage) NextPage.color = new Color(1,1,1,1);
        }

        Time.timeScale = 0.0f;
    }

    public override void Close() {
        base.Close();
        Time.timeScale = beforeTimeScale;
    }



    //public void SetVideo(string videoId) {
    //    VideoClip changeClip = VideoDataManager.Instance.GetVideoClip(videoId);
    //    if (changeClip != null) {
    //        Videoplayer.clip = changeClip;
    //        LastVideoId = videoId;
    //    }
    //}


    private void NextPage() {
        if (currentPage >= MaxPage - 1) return;
        if (currentPage == 0)
        {
            var beforeImage = Before.GetComponentInChildren<Image>();
            if (beforeImage) beforeImage.color = new Color(1,1,1,1);
        }

        PageCountImage[currentPage].sprite = Rose;
        currentPage++;
        PageCountImage[currentPage].sprite = CurrentRose;
        if (!Videoplayer.enabled) {
            Videoimage.color = new Color(1, 1, 1, 1);
            Videoplayer.enabled = true;
        }

        //�̹��� ������ ���� ��������Ʈ�� null�̸� �̹����� �Ⱥ��̰� ó��
        IconImage.sprite = IconImageSprites[currentPage];
        if (IconImage.sprite == null) IconImage.color = new Color(0, 0, 0, 0);
        else IconImage.color = new Color(1, 1, 1, 1);

        //���� ���������� �������� ������ �Ⱥ��̰� ó��
        Videoplayer.clip = VideoClips[currentPage];
        if (VideoClips[currentPage] == null)
        {
            Videoimage.color = new Color(0, 0, 0, 0);
            Videoplayer.enabled = false;
        }

        
        IconText.text = iconTextContents[currentPage];
        explanation.text = ContentList[currentPage];

        if (currentPage == MaxPage - 1) {
            var nextimage = Next.GetComponentInChildren<Image>();
            if (nextimage) nextimage.color = new Color(0, 0, 0, 0);
        }
        
    }
    private void BeforePage()
    {
        if (currentPage <= 0) return;
        if (currentPage == MaxPage - 1) {
            if (currentPage == MaxPage - 1)
            {
                var nextimage = Next.GetComponentInChildren<Image>();
                if(nextimage)nextimage.color = new Color(1,1,1,1);
            }
        }


        PageCountImage[currentPage].sprite = Rose;
        currentPage--;
        //�ϴ� �̹����� Ű�� ó��
        if (!Videoplayer.enabled)
        {
            Videoimage.color = new Color(1, 1, 1, 1);
            Videoplayer.enabled = true;
        }

        //�̹��� ������ ���� ��������Ʈ�� null�̸� �̹����� �Ⱥ��̰� ó��
        IconImage.sprite = IconImageSprites[currentPage];
        if (IconImage.sprite == null) IconImage.color = new Color(0, 0, 0, 0);
        else IconImage.color = new Color(1, 1, 1, 1);

        //�̹��� ������ ���� ��������Ʈ�� null�̸� �̹����� �Ⱥ��̰� ó��
        Videoplayer.clip = VideoClips[currentPage];
        if (VideoClips[currentPage] == null)
        {
            Videoimage.color = new Color(0, 0, 0, 0);
            Videoplayer.enabled = false;
        }


        PageCountImage[currentPage].sprite = CurrentRose;
        IconText.text = iconTextContents[currentPage];  
      
        explanation.text = ContentList[currentPage];
        if (currentPage == 0) { 
            var beforeImage = Before.GetComponentInChildren<Image>();
            if(beforeImage)beforeImage.color = new Color(0, 0, 0, 0);
        }

    }
}
