using UnityEngine;
using UnityEngine.UI;

public class LodingWidjet : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    Image image;
    bool MoveingType;
    float MoveTime;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        MoveTime += Time.time;
        Vector2 moveDir = new Vector2(1, 0);
        moveDir.x = MoveingType ? 1 : -1;
        //image.rectTransform.anchoredPosition += moveDir * Time.deltaTime * 100;
        if (MoveTime >= 5.0f) {
            MoveTime = 0;
            MoveingType = !MoveingType;
        }
    }
}
