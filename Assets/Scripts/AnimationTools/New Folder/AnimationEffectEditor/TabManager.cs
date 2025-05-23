// 탭 인터페이스 정의

using System.Collections.Generic;

public interface IEditorTab
{
    void Initialize();
    void OnGUI();
    void OnTabSelected();
    void OnTabUnselected();
    void Cleanup();
}

// 탭 관리자 클래스
public class TabManager
{
    private List<IEditorTab> _tabs = new List<IEditorTab>();
    private int _currentTabIndex = -1;
    
    public void RegisterTab(IEditorTab tab)
    {
        if (tab != null && !_tabs.Contains(tab))
        {
            _tabs.Add(tab);
            tab.Initialize();
        }
    }
    
    public void SelectTab(int index)
    {
        if (index >= 0 && index < _tabs.Count)
        {
            // 이전 탭에 탭 변경 알림
            if (_currentTabIndex >= 0 && _currentTabIndex < _tabs.Count)
            {
                _tabs[_currentTabIndex].OnTabUnselected();
            }
            
            // 새 탭 선택
            _currentTabIndex = index;
            
            // 새 탭에 활성화 알림
            _tabs[_currentTabIndex].OnTabSelected();
        }
    }
    
    public void DrawCurrentTab()
    {
        if (_currentTabIndex >= 0 && _currentTabIndex < _tabs.Count)
        {
            _tabs[_currentTabIndex].OnGUI();
        }
    }
    
    public int GetCurrentTabIndex()
    {
        return _currentTabIndex;
    }
    
    public int GetTabCount()
    {
        return _tabs.Count;
    }
    
    public string GetTabName(int index)
    {
        if (index >= 0 && index < _tabs.Count)
        {
            return _tabs[index].GetType().Name;
        }
        return "Unknown";
    }
    
    public void CleanupAllTabs()
    {
        foreach (var tab in _tabs)
        {
            tab.Cleanup();
        }
    }
}