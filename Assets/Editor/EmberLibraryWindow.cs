using UnityEngine;
using UnityEditor;
public class EmberLibraryWindow : EditorWindow
{
 string filter="";Vector2 scroll;
 [MenuItem("Garden/Original Ember Asset Library")] public static void Open(){GetWindow<EmberLibraryWindow>("Zasoby Ember Isles").Show();}
 void OnGUI(){filter=EditorGUILayout.TextField("Szukaj zasobu",filter);var library=AssetDatabase.LoadAssetAtPath<EmberSpriteLibrary>("Assets/ImportedEmber/EmberLibrary.asset");if(!library){EditorGUILayout.HelpBox("Import jest w toku.",MessageType.Info);return;}
  EditorGUILayout.LabelField("Zaimportowano: "+library.entries.Length+" sprite’ów z kotwicami i pochodzeniem.");scroll=EditorGUILayout.BeginScrollView(scroll);
  foreach(var entry in library.entries){if(!string.IsNullOrEmpty(filter)&&!entry.id.ToLowerInvariant().Contains(filter.ToLowerInvariant()))continue;EditorGUILayout.BeginHorizontal(GUILayout.Height(70));if(GUILayout.Button(AssetPreview.GetAssetPreview(entry.sprite),GUILayout.Width(85),GUILayout.Height(65)))Selection.activeObject=entry.sprite;EditorGUILayout.BeginVertical();EditorGUILayout.LabelField(entry.id,EditorStyles.boldLabel);EditorGUILayout.LabelField(entry.source,EditorStyles.miniLabel);EditorGUILayout.EndVertical();EditorGUILayout.EndHorizontal();}
  EditorGUILayout.EndScrollView();
 }
 [MenuItem("Garden/Play Original Sprite Garden")] public static void PlayGarden(){UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MojOgrodekSprite.unity");EditorApplication.isPlaying=true;}
}
