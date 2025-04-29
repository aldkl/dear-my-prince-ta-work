using UnityEngine;

public static class EditorPrefsManager
{
    private const string CELL_SIZE_KEY = "AnimEditorGridCellSize";
    private const string GRID_SIZE_X_KEY = "AnimEditorGridSizeX";
    private const string GRID_SIZE_Y_KEY = "AnimEditorGridSizeY";
    private const string LAST_SEARCH_QUERY_KEY = "AnimEditorLastSearchQuery";
    
#if UNITY_EDITOR
    public static void SaveGridSettings(float cellSize, Vector2Int gridSize)
    {
        UnityEditor.EditorPrefs.SetFloat(CELL_SIZE_KEY, cellSize);
        UnityEditor.EditorPrefs.SetInt(GRID_SIZE_X_KEY, gridSize.x);
        UnityEditor.EditorPrefs.SetInt(GRID_SIZE_Y_KEY, gridSize.y);
    }

    public static void LoadGridSettings(out float cellSize, out Vector2Int gridSize)
    {
        cellSize = UnityEditor.EditorPrefs.GetFloat(CELL_SIZE_KEY, 1f);
        int gridSizeX = UnityEditor.EditorPrefs.GetInt(GRID_SIZE_X_KEY, 10);
        int gridSizeY = UnityEditor.EditorPrefs.GetInt(GRID_SIZE_Y_KEY, 10);
        gridSize = new Vector2Int(gridSizeX, gridSizeY);
    }

    public static void SaveLastSearchQuery(string query)
    {
        UnityEditor.EditorPrefs.SetString(LAST_SEARCH_QUERY_KEY, query);
    }

    public static string LoadLastSearchQuery()
    {
        return UnityEditor.EditorPrefs.GetString(LAST_SEARCH_QUERY_KEY, "");
    }
#else
    public static void SaveGridSettings(float cellSize, Vector2Int gridSize) {}
    public static void LoadGridSettings(out float cellSize, out Vector2Int gridSize)
    {
        cellSize = 1f;
        gridSize = new Vector2Int(10, 10);
    }
    public static void SaveLastSearchQuery(string query) {}
    public static string LoadLastSearchQuery() { return ""; }
#endif
}
