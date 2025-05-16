using UnityEngine;


// MapManager에 대한 편집기 확장
#if UNITY_EDITOR
using UnityEditor;

[CustomEditor(typeof(MapManager))]
public class MapManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        MapManager mapManager = (MapManager)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(10);
        
        if (GUILayout.Button("시각화 새로고침"))
        {
            mapManager.RefreshMapSections();
        }
        
        EditorGUILayout.Space(5);
        
        // 현재 활성화된 섹션 표시 (읽기 전용)
        EditorGUILayout.LabelField("현재 활성화된 섹션", mapManager.GetCurrentSectionIndex().ToString());
    }
}

#endif
public class MapManager : MonoBehaviour
{
    private static MapManager _instance;
    
    [SerializeField] private GameObject mapSectionsRoot; // 맵 섹션들의 최상위 부모 오브젝트
    private Transform[] mapSections; // 맵 섹션 자식들의 Transform 배열
    
    [SerializeField] private int currentSectionIndex = 0; // 현재 활성화된 섹션 인덱스
    
    // 새로운 씬에서 인스턴스 찾기 위한 정적 프로퍼티
    public static MapManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // 현재 씬에서 MapManager 찾기
                _instance = FindFirstObjectByType<MapManager>();
                
                if (_instance == null)
                {
                    Debug.LogWarning("씬에 MapManager가 없습니다. 새로 생성합니다.");
                    GameObject obj = new GameObject("MapManager");
                    _instance = obj.AddComponent<MapManager>();
                }
            }
            return _instance;
        }
    }
    
    // 씬 로드 시 마다 MapManager 찾기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnSceneLoaded()
    {
        // 정적 인스턴스 초기화 - 씬이 변경될 때마다 호출됨
        _instance = null;
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            Init();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    public void Init()
    {
        // 맵 섹션 루트 찾아서 초기화
        RefreshMapSections();
        
        // 초기화 시 첫 번째 섹션과 그 앞의 섹션들 활성화
        UpdateVisibleSections();
    }
    
    // 맵 섹션 목록 새로고침 (씬 전환 후 호출)
    public void RefreshMapSections()
    {
        // 맵 섹션 루트가 설정되어 있지 않으면 태그로 찾기
        if (mapSectionsRoot == null)
        {
            // "MapSectionsRoot" 태그를 가진 하나의 게임오브젝트 찾기
            GameObject rootObj = GameObject.FindGameObjectWithTag("MapSectionsRoot");
            
            if (rootObj != null)
            {
                mapSectionsRoot = rootObj;
            }
            else
            {
                Debug.LogError("MapSectionsRoot 태그를 가진 오브젝트가 없습니다.");
                return;
            }
        }
        
        // 자식 오브젝트들을 배열로 가져오기
        int childCount = mapSectionsRoot.transform.childCount;
        mapSections = new Transform[childCount];
        
        for (int i = 0; i < childCount; i++)
        {
            mapSections[i] = mapSectionsRoot.transform.GetChild(i);
        }
        
        Debug.Log($"맵 섹션 {childCount}개 찾음");
    }

    // 표시할 맵 섹션 업데이트
    public void UpdateVisibleSections()
    {
        // 섹션이 없으면 새로고침
        if (mapSections == null || mapSections.Length == 0)
        {
            RefreshMapSections();
        }
        
        // 유효한 인덱스인지 확인
        if (currentSectionIndex < 0 || currentSectionIndex >= mapSections.Length)
        {
            Debug.LogWarning($"잘못된 맵 섹션 인덱스: {currentSectionIndex}. 유효 범위: 0-{mapSections.Length-1}");
            return;
        }

        
        // 모든 맵 섹션을 일단 비활성화
        for (int i = 0; i < mapSections.Length; i++)
        {
            if (mapSections[i] != null)
            {
                bool shouldBeActive = (i >= currentSectionIndex);
                mapSections[i].gameObject.SetActive(shouldBeActive);
            }
        }
    }
    
    // 섹션 인덱스 이동
    public void MoveToNextSection(int offset)
    {
        currentSectionIndex += offset;
    }
    
    
    // 현재 활성화된 섹션 인덱스 반환
    public int GetCurrentSectionIndex()
    {
        return currentSectionIndex;
    }
    
    // MapSectionsRoot 수동으로 설정하는 메서드
    public void SetMapSectionsRoot(GameObject root)
    {
        if (root != null)
        {
            mapSectionsRoot = root;
            RefreshMapSections();
        }
    }
    
}