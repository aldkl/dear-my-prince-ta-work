using System;
using System.Collections.Generic;

public static class ListUtil
{
    private static class EmptyListHolder<T>
    {
        public static readonly List<T> EmptyList = new List<T>(0);
    }

    public static List<T> Empty<T>()
    {
        return EmptyListHolder<T>.EmptyList;
    }
}