using UnityEngine;


[DefaultExecutionOrder(-100)] // 다른 스크립트보다 먼저 실행되도록 설정
public class MapSectionsRoot : MonoBehaviour
{
    private void OnEnable()
    {
        // 이 오브젝트가 활성화될 때 MapManager에 자신을 등록
        if (MapManager.Instance != null)
        {
            MapManager.Instance.SetMapSectionsRoot(gameObject);
        }
    }
    
    private void OnValidate()
    {
        // 태그가 "MapSectionsRoot"가 아니면 경고 표시
        if (gameObject.tag != "MapSectionsRoot")
        {
            Debug.LogWarning("이 GameObject의 태그는 'MapSectionsRoot'로 설정되어야 합니다.", this);
        }
    }
    
    // Inspector에서 자식 섹션들의 정보를 표시하기 위한 도우미 메서드
    public int GetChildCount()
    {
        return transform.childCount;
    }
    
    public Transform GetChild(int index)
    {
        if (index >= 0 && index < transform.childCount)
        {
            return transform.GetChild(index);
        }
        return null;
    }
}