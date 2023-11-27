using System;
using System.Collections.Generic;
using System.Linq;

public class AssetCache<T>
    where T : class
{
    private readonly Action<T> _disposeAction;
    private readonly Dictionary<string, LoadedAsset<T>> _cacheMap;

    public AssetCache(Action<T> disposeAction, IEnumerable<LoadedAsset<T>> items)
    {
        _disposeAction = disposeAction;
        _cacheMap = items.ToDictionary((asset) => asset.FullPath, asset => asset);
    }

    public void Dispose()
    {
        var array = _cacheMap.Values.ToArray();

        foreach (var item in array)
        {
            if (item.Value != null)
            {
                _disposeAction(item.Value);
            }
        }

        _cacheMap.Clear();
    }

    public bool TryGetValue(string key, out T asset)
    {
        asset = null;

        if (_cacheMap.TryGetValue(key, out var resource) && resource.Value != null)
        {
            asset = resource.Value;
            return true;
        }

        return false;
    }

    public bool TryAdd(LoadedAsset<T> asset)
    {
        return _cacheMap.TryAdd(asset.FullPath, asset);
    }
}
