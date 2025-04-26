using UnityEngine;

public class ItemDataManager : Singleton<ItemDataManager>
{
    private IDataRepository<ItemData> _itemRepository;
    private IDataRepository<ItemData> itemRepository => _itemRepository ??= DataManager.Instance.GetRepository<ItemData>();

    public ItemData FindItemDataById(string key)
    {
        var data = itemRepository.FindById(e=> e.key, key);
        return data;
    }
}
