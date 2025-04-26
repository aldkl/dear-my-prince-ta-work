using System;
using System.Linq;
using UnityEngine;

public class StateCheckerTypeManager
{
    public static StateCheckerType[] stateCheckerTypes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    public static void Init()
    {
        LoadAllStateSOs();
    }

    private static void LoadAllStateSOs()
    {
        stateCheckerTypes = Enum.GetValues(typeof(StateCheckerType))
            .Cast<StateCheckerType>()
            .ToArray();
    }
}