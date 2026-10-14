using System;
using Ember.TintMask;
using UnityEngine;

namespace Ember.TintMask.Rendering
{
    public static class TintMaskMaterials
    {
        public const string ShaderName = "Ember/Built-in/Tint Mask";
        public const string MaterialPath = "Assets/Materials/EmberTintMask.mat";
        // Returns an owned material. Caller disposes it; this never assigns a renderer.
        // Mask UVs are local to the sprite rect. Rotated/packed atlas sprites require a separate mapping.
        public static Material Create(Sprite sprite, Texture2D mask, string family, string[] zones = null, int woodChannel = 0, Texture2D woodRamp = null)
        {
            if (!sprite) throw new ArgumentException("Missing sprite");
            if (sprite.packed) throw new ArgumentException("Packed sprite requires explicit atlas UV mapping");
            var flower = family == "flower";
            var tint = flower || TintBlend.BuildingUsesTintMask(family);
            if (tint && (!mask || mask.width != sprite.rect.width || mask.height != sprite.rect.height)) throw new ArgumentException("Sprite and mask dimensions differ");
            if (woodRamp && (woodRamp.width != 256 || woodRamp.height != 1)) throw new ArgumentException("Wood ramp requires 256x1");
            var shader = Shader.Find(ShaderName);
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Built-in tint shader unavailable");
            var colors = TintBlend.NormalizeZones(zones);
            var material = new Material(shader) { name = "TintMask-" + family };
            material.SetTexture("_MainTex", sprite.texture);
            material.SetTexture("_MaskTex", tint ? mask : Texture2D.blackTexture);
            material.SetFloat("_Mode", flower ? 1 : tint ? 2 : 0);
            material.SetFloat("_WoodChannel", TintBlend.NormalizeWoodChannel(woodChannel));
            material.SetFloat("_UseWood", tint && !flower && woodRamp ? 1 : 0);
            if (woodRamp) material.SetTexture("_WoodTex", woodRamp);
            for (var i = 0; i < 4; i++)
                material.SetVector("_Zone" + i, new Vector4((float)TintColor.HexToLinearChannel(colors[i], 0), (float)TintColor.HexToLinearChannel(colors[i], 1), (float)TintColor.HexToLinearChannel(colors[i], 2), 1));
            // Unpacked Tight meshes can trim textureRect; masks use the original sprite rectangle.
            var rect = sprite.rect;
            material.SetVector("_SpriteRect", new Vector4(rect.x / sprite.texture.width, rect.y / sprite.texture.height, rect.width / sprite.texture.width, rect.height / sprite.texture.height));
            return material;
        }
    }
}
