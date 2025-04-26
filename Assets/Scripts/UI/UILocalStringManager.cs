using UnityEngine;

public class UILocalStringManager : MonoBehaviourSingleton<UILocalStringManager>
{
    private IDataRepository<UIStringData> _UIStringRepository;
    private IDataRepository<UIStringData> UIStringRepository => _UIStringRepository ??= DataManager.Instance.GetRepository<UIStringData>();

    public string FindById(string key)
    {
        var content = UIStringRepository.FindById(e => e.Key, key);
        return content.Content;
    }
    
    public string Find(string category, string key)
    {
        var content = UIStringRepository.Find(e => e.Key == key && e.Category == category);
        return content.Content;
    }
}
