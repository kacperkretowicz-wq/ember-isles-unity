using System;
using UnityEngine;
[Serializable] public class ImportedSpriteRecord {public string id,source,sha256;public Sprite sprite;}
[CreateAssetMenu(menuName="Mój Ogródek/Sprite Library")] public class EmberSpriteLibrary : ScriptableObject {public ImportedSpriteRecord[] entries;}
