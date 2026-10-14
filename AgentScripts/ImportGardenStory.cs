using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class ImportGardenStory
{
    public static string Import()
    {
        const string sourcePath = "Assets/Data/GardenStorySource.json";
        const string targetPath = "Assets/Data/GardenStoryBook.asset";
        var source = JsonUtility.FromJson<GardenStorySource>(File.ReadAllText(sourcePath));
        if (source?.chapters?.Length != 14 || source.taskKinds?.Length != 25) throw new Exception("Expected 14 source chapters and 25 task kinds.");
        var first = source.chapters[0];
        if (first.id != "first_spring" || first.tasks.Length != 3 || first.tasks[0].kind != "plant" || first.tasks[0].count != 3 || first.tasks[1].kind != "water" || first.tasks[1].count != 4 || first.tasks[2].kind != "harvest" || first.tasks[2].count != 2 || first.reward.coins != 60 || first.reward.wisdom != 20) throw new Exception("First source chapter changed.");
        var book = AssetDatabase.LoadAssetAtPath<GardenStoryBook>(targetPath);
        if (!book)
        {
            book = ScriptableObject.CreateInstance<GardenStoryBook>();
            AssetDatabase.CreateAsset(book, targetPath);
        }
        book.sourcePath = source.sourcePath;
        book.sourceCommit = source.sourceCommit;
        book.sourceSha256 = source.sourceSha256;
        book.chapters = source.chapters;
        book.taskKinds = source.taskKinds;
        EditorUtility.SetDirty(book);
        AssetDatabase.SaveAssets();
        return "Imported 14 original chapters and 25 task kinds. First chapter: plant 3 / water 4 / harvest 2, reward 60 coins + 20 wisdom.";
    }

    public static string Apply() => Import();
}
