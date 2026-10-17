using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Klocki uGUI panelu straganu (T14): węzły, napisy, przyciski i proste kształty rysowane kodem (zaokrąglony prostokąt, koło,
/// kłódka, zegar, niebo). Bez nowych plików graficznych i bez napisów na grafice — wszystkie napisy to prawdziwy tekst gry.
/// Kolory z tokenów STYLE_BIBLE_v1 (tusz #55321b, krem #fffaf0, rant #dcc296, zieleń #68aa45, czerwień #e4513a).
/// </summary>
public static class GardenStallPanelKit
{
    public static readonly Color Ink = Hex(0x55321b), SoftInk = Hex(0x7b5a3c), Cream = Hex(0xfffaf0), Paper = Hex(0xfcf0d8), PaperShadow = Hex(0xf2e2c0),
        Sand = Hex(0xdcc296), Green = Hex(0x68aa45), DeepGreen = Hex(0x3b6a24), Gold = Hex(0xeca63e), Red = Hex(0xe4513a), Peach = Hex(0xfbd2ac),
        SkyTop = Hex(0xbfe3ee), SkyBottom = Hex(0xcfe8b8), Wood = Hex(0xb7834f), WoodDark = Hex(0x8a5a3a), WoodLight = Hex(0xd9a066),
        Awning = Hex(0xe9765f), AwningCream = Hex(0xfff4e4), Leaf = Hex(0x9cb48a), Tile = Hex(0xfffdf7), TileEdge = Hex(0xe8d3ab);

    public static Color Hex(int rgb, float alpha = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    public static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static Image Img(string name, Transform parent, Color color, Sprite sprite = null, bool raycast = false)
    {
        var image = Node(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        return image;
    }

    public static Text Txt(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
    {
        var text = Node(name, parent).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = anchor;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    public static Button Btn(string name, Transform parent, Font font, string label, int size, Color background, Color ink, UnityAction action, out Text text, float radius = 18)
    {
        var image = Img(name, parent, background, Rounded(radius), true);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (action != null) button.onClick.AddListener(action);
        text = Txt("Napis", image.transform, font, size, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
        Fill(text.rectTransform, 8, 2, 8, 2);
        text.text = label;
        return button;
    }

    /// <summary>Prostokąt od lewego górnego rogu rodzica (y w dół).</summary>
    public static void TopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>Rozciągnięcie na rodzica z marginesami (lewy, górny, prawy, dolny).</summary>
    public static void Fill(RectTransform rect, float left, float top, float right, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    /// <summary>Pas na pełną szerokość rodzica (z marginesami), od góry, o stałej wysokości.</summary>
    public static void Band(RectTransform rect, float left, float right, float top, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    /// <summary>Prostokąt przyklejony do dolnej krawędzi rodzica, x od środka.</summary>
    public static void Bottom(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
        rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    // ---- Kształty rysowane kodem (biały kształt, kolor z Image.color) ----

    static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
    static Sprite circle, ring, padlock, clock, sky;

    /// <summary>Zaokrąglony prostokąt jako sprite 9-slice (narożnik = promień w jednostkach Canvasu).</summary>
    public static Sprite Rounded(float radius)
    {
        int r = Mathf.Max(2, Mathf.RoundToInt(radius));
        if (rounded.TryGetValue(r, out var cached) && cached != null) return cached;
        int size = r * 2 + 6;
        float lo = r + 2, hi = size - r - 2;
        var sprite = Draw("Stragan · zaokrąglenie " + r, size, size, (x, y) =>
        {
            float dx = x - Mathf.Clamp(x, lo, hi), dy = y - Mathf.Clamp(y, lo, hi);
            return r - Mathf.Sqrt(dx * dx + dy * dy) + .5f;
        }, new Vector4(lo, lo, lo, lo));
        rounded[r] = sprite;
        return sprite;
    }

    public static Sprite Circle => circle != null ? circle : circle = Draw("Stragan · koło", 64, 64, (x, y) => 30.5f - Distance(x, y, 32, 32));

    public static Sprite Ring => ring != null ? ring : ring = Draw("Stragan · obręcz", 64, 64, (x, y) =>
    {
        float d = Distance(x, y, 32, 32);
        return Mathf.Min(30.5f - d, d - 23.5f);
    });

    /// <summary>Kłódka 40×40: kabłąk nad korpusem z dziurką na klucz.</summary>
    public static Sprite Padlock => padlock != null ? padlock : padlock = Draw("Stragan · kłódka", 40, 40, (x, y) =>
    {
        float bx = x - Mathf.Clamp(x, 9, 31), by = y - Mathf.Clamp(y, 5, 20);
        float body = Distance(x, y, 20, 13) < 3f ? 0 : 5.5f - Mathf.Sqrt(bx * bx + by * by);
        float d = Distance(x, y, 20, 25);
        float shackle = y >= 25 ? Mathf.Min(12.5f - d, d - 7.5f) : 0;
        return Mathf.Max(body, shackle);
    });

    /// <summary>Zegar 40×40 (kafel „W kolejce odkryć”).</summary>
    public static Sprite Clock => clock != null ? clock : clock = Draw("Stragan · zegar", 40, 40, (x, y) =>
    {
        float d = Distance(x, y, 20, 20);
        float face = Mathf.Min(18.5f - d, d - 14f);
        float up = x >= 18.5f && x <= 21.5f && y >= 19 && y <= 31 ? 1 : 0;
        float side = y >= 18.5f && y <= 21.5f && x >= 19 && x <= 28 ? 1 : 0;
        return Mathf.Max(face, Mathf.Max(up, side));
    });

    /// <summary>Niebo nad straganem: gradient #bfe3ee → #cfe8b8 (R04).</summary>
    public static Sprite Sky => sky != null ? sky : sky = Draw("Stragan · niebo", 4, 64, (x, y) => 1, default, (x, y) => Color.Lerp(SkyBottom, SkyTop, y / 64f));

    static float Distance(float x, float y, float cx, float cy) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

    static Sprite Draw(string name, int width, int height, Func<float, float, float> coverage, Vector4 border = default, Func<float, float, Color> color = null)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var tint = color != null ? color(x + .5f, y + .5f) : Color.white;
                tint.a *= Mathf.Clamp01(coverage(x + .5f, y + .5f));
                pixels[y * width + x] = tint;
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
        sprite.name = name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}

/// <summary>Przeciągnięcie arkusza w dół o co najmniej 80 j. zamyka panel (spec T14 §2). Siatka i lista przewijają się same (ScrollRect).</summary>
public sealed class GardenStallSheetDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public GardenStallPanelView view;
    Vector2 start;
    bool active;

    public void OnBeginDrag(PointerEventData eventData) =>
        active = RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.pressPosition, eventData.pressEventCamera, out start);

    public void OnDrag(PointerEventData eventData)
    {
        if (active && view != null) view.DragSheet(Offset(eventData));
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!active || view == null) return;
        active = false;
        view.EndDrag(Offset(eventData));
    }

    float Offset(PointerEventData eventData) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.position, eventData.pressEventCamera, out var now) ? start.y - now.y : 0;
}

/// <summary>
/// Host panelu w grze: te same operacje co GardenStallPanelHost, ale przez NativeGarden — odświeżenie HUD, zapis profilu,
/// fabuła („sell” do rozdziału 2), wypłata z kolejki z lotem monet i komunikat w pasku statusu.
/// </summary>
public sealed class GardenStallPanelGardenHost : GardenStallPanelHost
{
    readonly NativeGarden garden;
    public GardenStallPanelGardenHost(NativeGarden garden) { this.garden = garden; }

    public override UnityGardenSave Save => garden != null ? garden.state : null;
    public override double NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public override string[] Species => garden.StallSeedSpecies();
    public override GardenMapBuild MapBuild => garden.MapBuild;
    public override PlantRule Rule(string id) => garden.RuleForSpecies(id);
    public override bool CanGrow(string id) => garden.CanGrowSpecies(id);
    public override IList<string> RecentSales => garden.RecentStallSales;

    public override bool BuySeeds(string id, int count)
    {
        bool ok = garden.BuySeedsForSpecies(id, count);
        LastMessage = garden.LastStatus;
        return ok;
    }

    public override bool SetKeep(string id, bool keep)
    {
        bool changed = garden.SetStallKeep(id, keep);
        if (changed) LastMessage = garden.LastStatus;
        return changed;
    }

    public override GardenStallResult OpenLot(string id, string quality, string color, int count)
    {
        var result = garden.OpenStallLot(id, quality, color, count);
        LastMessage = result.message;
        return result;
    }

    public override GardenStallResult ConfirmLot()
    {
        var result = garden.ConfirmStallLot();
        LastMessage = result.message;
        return result;
    }

    public override GardenStallResult CancelLot()
    {
        if (!GardenStallPanelModel.HasLot(Save)) return GardenStallResult.Reject("Nie ma otwartej sprzedaży.");
        var result = garden.CancelStallLot();
        LastMessage = result.message;
        return result;
    }

    public override GardenStallSale ServeQueue()
    {
        var sale = garden.ServeStallQueueNow();
        LastMessage = sale.message ?? garden.LastStatus;
        return sale;
    }

    public override bool OpenMarket()
    {
        bool ok = garden.BuyMapUnlock(GardenMapUnlocks.StallId);
        LastMessage = garden.LastStatus;
        return ok;
    }
}
