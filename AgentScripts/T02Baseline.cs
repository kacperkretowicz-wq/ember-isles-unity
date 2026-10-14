using UnityEditor;
public static class T02Baseline
{
    public static string Main()
    {
        ProtectedGarden.CreateBaseline();
        AssetDatabase.Refresh();
        return "Created proposed baseline; owner signature PENDING. " + ProtectedGarden.Run(true);
    }
}
