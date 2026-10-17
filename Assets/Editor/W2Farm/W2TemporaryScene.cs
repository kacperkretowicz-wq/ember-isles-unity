using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ember.W2Farm
{
    // Unity cannot add another Editor scene while an untitled scene is open.
    // Save only our own empty scaffolds, before adding any transient objects.
    public sealed class W2TemporaryScene : IDisposable
    {
        public Scene Scene { get; private set; }
        readonly string path;
        bool disposed;
        W2TemporaryScene(Scene scene,string path) { Scene=scene;this.path=path; }

        public static void RequireSavedScenes()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("W2 wymaga EditMode.");
            for(int i=0;i<SceneManager.sceneCount;i++)
            {
                var scene=SceneManager.GetSceneAt(i);
                if(string.IsNullOrEmpty(scene.path))
                    throw new InvalidOperationException("W2: scena bez ścieżki — zapisz ją samodzielnie przed budową. W2 nie zapisuje ani nie zamyka scen wejściowych.");
            }
        }

        public static W2TemporaryScene CreateAdditive()
        {
            RequireSavedScenes();
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try { return SaveEmpty(scene); }
            catch { EditorSceneManager.CloseScene(scene,true);throw; }
            finally { if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous); }
        }

        public static W2TemporaryScene SaveEmpty(Scene scene)
        {
            if(!scene.IsValid()||!scene.isLoaded||!string.IsNullOrEmpty(scene.path)||scene.GetRootGameObjects().Length!=0)
                throw new InvalidOperationException("W2 zapisuje tylko własną nową pustą scenę.");
            string path=W2FarmGenerator.Generated+"Session-"+Guid.NewGuid().ToString("N")+".unity";
            if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Nie zapisano pustej sceny W2: "+path);
            return new W2TemporaryScene(scene,path);
        }

        public void Dispose()
        {
            if(disposed)return;
            if(Scene.IsValid()&&Scene.isLoaded)
            {
                if(SceneManager.sceneCount==1)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                else if(!EditorSceneManager.CloseScene(Scene,true))throw new IOException("Nie zamknięto własnej sceny W2.");
            }
            if(File.Exists(path))
            {
                // Preserve even these synthetic, empty assets before removing them.
                string backup=Path.Combine(Path.GetTempPath(),"ember-w2-scenes",Path.GetFileNameWithoutExtension(path));
                Directory.CreateDirectory(backup);
                File.Copy(path,Path.Combine(backup,Path.GetFileName(path)),true);
                if(File.Exists(path+".meta"))File.Copy(path+".meta",Path.Combine(backup,Path.GetFileName(path)+".meta"),true);
                if(!AssetDatabase.DeleteAsset(path))throw new IOException("Nie usunięto tymczasowego assetu W2: "+path);
            }
            disposed=true;
        }
    }
}
