using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대미지 표시 객체 풀링 시스템 (싱글톤)
/// </summary>
public class DamageDisplayPool
{
    // 싱글톤 인스턴스
    private static DamageDisplayPool instance;
    public static DamageDisplayPool Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new DamageDisplayPool();
            }
            return instance;
        }
    }
    
    // 풀링할 프리팹
    private GameObject damageDisplayPrefab;
    
    // 초기 풀 크기
    private int initialPoolSize = 20;
    
    // 사용할 렌더러 타입
    private System.Type rendererType;
    
    // 대미지 표시 객체 풀
    private Queue<IDamageDisplay> pool = new Queue<IDamageDisplay>();
    
    // 현재 활성화된 모든 대미지 표시 객체
    private List<IDamageDisplay> activeDisplays = new List<IDamageDisplay>();
    
    // 풀 콘테이너 오브젝트
    private Transform poolContainer;
    
    // 프라이빗 생성자 (싱글톤)
    private DamageDisplayPool() { }
    
    /// <summary>
    /// 풀 초기화
    /// </summary>
    /// <param name="prefab">대미지 표시 객체 프리팹</param>
    /// <param name="initialSize">초기 풀 크기</param>
    /// <param name="rendererType">사용할 렌더러 타입 (TextDamageRenderer 또는 ImageDamageRenderer)</param>
    public void Initialize(GameObject prefab, int initialSize, System.Type rendererType)
    {
        this.damageDisplayPrefab = prefab;
        this.initialPoolSize = initialSize;
        this.rendererType = rendererType;
        
        // 렌더러 타입 검증
        if (!typeof(IDamageDisplayRenderer).IsAssignableFrom(rendererType))
        {
            Debug.LogError($"DamageDisplayPool: Provided type {rendererType.Name} does not implement IDamageDisplayRenderer!");
            return;
        }
        
        // 풀 컨테이너 생성
        GameObject containerObj = new GameObject("DamageDisplayPool");
        poolContainer = containerObj.transform;
        GameObject.DontDestroyOnLoad(containerObj);
        
        // 초기 풀 생성
        CreateInitialPool();
    }
    
    /// <summary>
    /// 초기 풀 생성
    /// </summary>
    private void CreateInitialPool()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateNewDisplayObject();
        }
    }
    
    /// <summary>
    /// 새 대미지 표시 객체 생성
    /// </summary>
    private void CreateNewDisplayObject()
    {
        if (damageDisplayPrefab == null)
        {
            Debug.LogError("DamageDisplayPool: Damage display prefab is not set!");
            return;
        }
        
        // 프리팹 인스턴스화
        GameObject newObj = GameObject.Instantiate(damageDisplayPrefab, poolContainer);
        newObj.SetActive(false);
        
        // 대미지 표시 컴포넌트 가져오기
        IDamageDisplay display = newObj.GetComponent<IDamageDisplay>();
        if (display == null)
        {
            Debug.LogError("DamageDisplayPool: Prefab does not have IDamageDisplay component!");
            GameObject.Destroy(newObj);
            return;
        }
        
        // 렌더러 생성 및 설정
        IDamageDisplayRenderer renderer = (IDamageDisplayRenderer)newObj.GetComponent(rendererType);
        if (renderer == null)
        {
            // 렌더러가 없으면 추가
            renderer = (IDamageDisplayRenderer)newObj.AddComponent(rendererType);
        }
        
        // 렌더러 설정
        display.SetRenderer(renderer);
        
        // 풀에 추가
        pool.Enqueue(display);
    }
    
    /// <summary>
    /// 대미지 표시 객체 가져오기
    /// </summary>
    public IDamageDisplay Get()
    {
        if (pool.Count == 0)
        {
            CreateNewDisplayObject();
        }
        
        IDamageDisplay display = pool.Dequeue();
        activeDisplays.Add(display);
        return display;
    }
    
    /// <summary>
    /// 대미지 표시 객체 반환하기
    /// </summary>
    public void Return(IDamageDisplay display)
    {
        if (display == null) return;
        
        display.Hide();
        activeDisplays.Remove(display);
        pool.Enqueue(display);
    }
    
    /// <summary>
    /// 모든 활성 대미지 표시 객체 반환
    /// </summary>
    public void ReturnAll()
    {
        // 복사본으로 작업 (리스트 수정 중에 순회하면 오류 발생 가능)
        List<IDamageDisplay> displaysCopy = new List<IDamageDisplay>(activeDisplays);
        foreach (var display in displaysCopy)
        {
            Return(display);
        }
        
        // 확실하게 비우기
        activeDisplays.Clear();
    }
    
    /// <summary>
    /// 대미지 표시 (헬퍼 메소드)
    /// </summary>
    public void ShowDamage(int amount, Vector3 position, DamageType type = DamageType.Normal)
    {
        IDamageDisplay display = Get();
        display.ShowDamage(amount, position, type);
    }
}