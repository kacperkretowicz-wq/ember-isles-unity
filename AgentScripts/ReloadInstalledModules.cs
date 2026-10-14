using System;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ReloadInstalledModules
{
 public static string SaveAndExit()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before module reload.");
  if(!EditorSceneManager.SaveOpenScenes())throw new InvalidOperationException("Scene save failed; editor remains open.");
  AssetDatabase.SaveAssets();EditorApplication.delayCall+=()=>EditorApplication.Exit(0);
  return "Saved scenes and assets. Editor will restart to load newly installed mobile postprocessors.";
 }
}
