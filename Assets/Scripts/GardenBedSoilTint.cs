using UnityEngine;

// Tints a bed's soil sprite from moisture. Not saved on the scene: NativeGarden calls Paint.
public sealed class GardenBedSoilTint : MonoBehaviour
{
    public SpriteRenderer soil;

    public void Apply(double moisture, double dryBelow) => Paint(soil, moisture, dryBelow);

    public static void Paint(SpriteRenderer soil, double moisture, double dryBelow)
    {
        if (!soil) return;
        var look = GardenCultivationRules.SoilLookFor(moisture, dryBelow);
        soil.color = new Color((float)look.red, (float)look.green, (float)look.blue, 1f);
    }
}
