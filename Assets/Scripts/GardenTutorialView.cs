using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime tutorial card, idle arrow and Basia's stall. Built in code, like the audio panel.
/// Sprzedaj confirms the quoted lot. Anuluj and Zamknij leave the basket and the coins alone.
/// Krok „market”: przycisk „Plac targowy” kupuje plac (NativeGarden.BuyMapUnlock) — dopóki scena W2 nie ma tabliczki z kłódką.
/// It does not edit the scene or spawn a player character.
/// </summary>
public sealed class GardenTutorialView : MonoBehaviour
{
    NativeGarden garden;
    Font font;
    GameObject root, welcome, guide, arrow, stall, parcel, doneCard;
    Text stepLabel, hintLabel, welcomeBody, arrowLabel, stallBody, parcelBody, doneBody;
    Button skipButton, guideSkip, helpButton, welcomeNext, arrowDismiss, stallOpen, stallConfirm, stallClose, parcelOpen, doneClose, marketOpen;
    bool built, doneCardClosed;
    public Button SkipButton => skipButton;
    public Button GuideSkipButton => guideSkip;
    public Button HelpButton => helpButton;
    public Button WelcomeNextButton => welcomeNext;
    public Button ArrowDismissButton => arrowDismiss;
    public Button StallConfirmButton => stallConfirm;
    public Button StallCancelButton => stallClose;
    public Button ParcelOpenButton => parcelOpen;
    public Button MarketOpenButton => marketOpen;
    public Text StepLabel => stepLabel;
    public int ArrowCount => arrow != null && arrow.activeSelf ? 1 : 0;

    public void Configure(NativeGarden value)
    {
        if (built || value == null || value.hud == null || value.coinsLabel == null) return;
        garden = value;
        font = value.coinsLabel.font;
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var parent = (RectTransform)value.hud.transform;
        root = new GameObject("Samouczek", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        Stretch((RectTransform)root.transform);
        welcome = Card(root.transform, "Powitanie", out welcomeBody);
        welcomeNext = Button(welcome.transform, "Dalej", 0, -120, WelcomeNext);
        skipButton = Button(welcome.transform, "Pomiń", 0, -190, Skip);
        guide = new GameObject("Pasek samouczka", typeof(RectTransform), typeof(Image));
        guide.transform.SetParent(root.transform, false);
        var guideRect = (RectTransform)guide.transform;
        guideRect.anchorMin = new Vector2(0.5f, 1f);
        guideRect.anchorMax = new Vector2(0.5f, 1f);
        guideRect.pivot = new Vector2(0.5f, 1f);
        guideRect.anchoredPosition = new Vector2(0, -12);
        guideRect.sizeDelta = new Vector2(500, 188);
        guide.GetComponent<Image>().color = Paper;
        stepLabel = Label(guideRect, "", 22, InkGreen);
        Position(stepLabel.rectTransform, 0, 58, 440, 36);
        hintLabel = Label(guideRect, "", 18, Ink);
        Position(hintLabel.rectTransform, 0, 8, 440, 64);
        helpButton = Button(guide.transform, "Pomoc", -165, -68, AskHelp);
        guideSkip = Button(guide.transform, "Pomiń", 165, -68, Skip);
        arrow = new GameObject("Strzałka pomocy", typeof(RectTransform), typeof(Image));
        arrow.transform.SetParent(root.transform, false);
        var arrowRect = (RectTransform)arrow.transform;
        Position(arrowRect, 0, -40, 420, 120);
        arrow.GetComponent<Image>().color = new Color(0.98f, 0.93f, 0.75f, 1f);
        arrowLabel = Label(arrowRect, "", 18, Ink);
        Position(arrowLabel.rectTransform, 0, 22, 400, 64);
        arrowDismiss = Button(arrow.transform, "Rozumiem", 0, -38, DismissArrow);
        stall = Card(root.transform, "Stragan", out stallBody);
        stallOpen = Button(guide.transform, "Stragan", 0, -68, () => { stall.SetActive(true); stall.transform.SetAsLastSibling(); });
        marketOpen = Button(guide.transform, "Plac targowy", 0, -68, OpenMarket);
        stallConfirm = Button(stall.transform, "Sprzedaj", -80, -90, ConfirmSale);
        stallClose = Button(stall.transform, "Anuluj", 80, -90, CancelSale);
        Button(stall.transform, "Zamknij", 0, -160, CancelSale);
        parcel = Card(root.transform, "Paczuszka", out parcelBody);
        parcelOpen = Button(parcel.transform, "Otwórz paczuszkę", 0, -120, OpenParcel);
        Button(parcel.transform, "Zamknij", 0, -190, () => parcel.SetActive(false));
        doneCard = Card(root.transform, "Koniec", out doneBody);
        doneClose = Button(doneCard.transform, "Zamknij", 0, -120, () => { doneCardClosed = true; doneCard.SetActive(false); });
        built = true;
        Redraw(Now());
    }

    public void Redraw(double nowMs)
    {
        if (!built || garden == null || garden.state == null) return;
        var save = garden.state;
        bool active = GardenTutorial.Active(save);
        bool dialog = active && save.tutorial.welcomeLine < GardenTutorial.WelcomeLines.Length && save.tutorial.step == "welcome";
        welcome.SetActive(dialog);
        if (dialog)
        {
            welcomeBody.text = "Pani Halina\n\n" + GardenTutorial.WelcomeLines[save.tutorial.welcomeLine];
            welcomeNext.GetComponentInChildren<Text>().text = save.tutorial.welcomeLine == GardenTutorial.WelcomeLines.Length - 1 ? "Zaczynamy!" : "Dalej";
        }
        bool showGuide = active && !dialog;
        guide.SetActive(showGuide);
        if (showGuide && GardenTutorial.TryProgress(save, out var progress))
        {
            stepLabel.text = progress.label;
            hintLabel.text = progress.hint;
        }
        bool arrowOn = GardenTutorial.IdleArrowVisible(save, nowMs);
        arrow.SetActive(arrowOn);
        if (arrowOn)
        {
            arrowLabel.text = GardenTutorial.Active(save) ? GardenTutorial.StepText(save.tutorial.step) : "";
            if (arrow.transform.parent != null) arrow.transform.SetAsLastSibling();
        }
        bool market = GardenTutorial.WaitsForMarket(save);
        marketOpen.gameObject.SetActive(market);
        if (market) marketOpen.GetComponentInChildren<Text>().text = "Plac · " + GardenTutorial.CoinPhrase(GardenMapUnlocks.StallCoins);
        var preview = GardenTutorial.Preview(save);
        bool sell = active && save.tutorial.step == "sell";
        stallOpen.gameObject.SetActive(sell);
        if (!sell) stall.SetActive(false);
        else if (preview.ready)
        {
            garden.PrepareStallOffer(nowMs);
            string crop = preview.species;
            var rule = garden.RuleForSpecies(preview.species);
            if (rule != null && !string.IsNullOrEmpty(rule.name)) crop = rule.name;
            stallBody.text = preview.customerName + "\n\n" + preview.line + "\n\n" + crop + " · " + GardenCropInventory.QualityName(preview.quality)
                + "\nIlość: " + preview.count.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "\nKwota: " + GardenTutorial.CoinPhrase(preview.totalCoins)
                + "\n\nPotwierdź, jeśli cena i liczba się zgadzają.";
        }
        else stallBody.text = "Basia zza płotu poczeka, aż w koszyku będzie plon.";
        var day = GardenFirstDay.Status(save, DateTime.Now);
        parcel.SetActive(day.visible);
        if (day.visible)
        {
            parcelBody.text = GardenFirstDay.CardTitle + "\n\n" + GardenFirstDay.CardBody(day);
            parcelOpen.gameObject.SetActive(day.ready);
        }
        bool finished = GardenTutorial.IsNewProfile(save) && GardenTutorial.JustFinished(save.tutorial, nowMs) && !doneCardClosed && !active;
        doneCard.SetActive(finished);
        if (finished) doneBody.text = "To wszystko\n\n" + GardenTutorial.StepText("done");
        root.transform.SetAsLastSibling();
    }

    void LateUpdate()
    {
        if (!built || garden == null || garden.state == null) return;
        double now = Now();
        if (GardenTutorial.NotifyGiftReady(garden.state, now)) garden.PersistTutorial();
        if (GardenTutorial.SettleMarket(garden.state, now, garden.RuleForSpecies)) garden.PersistTutorial();
        Redraw(now);
    }

    void WelcomeNext()
    {
        var tutorial = garden.state.tutorial;
        if (tutorial.welcomeLine < GardenTutorial.WelcomeLines.Length) tutorial.welcomeLine++;
        garden.PersistTutorial();
        Redraw(Now());
    }

    void Skip()
    {
        GardenTutorial.Skip(garden.state, Now());
        garden.PersistTutorial();
        garden.Status("Samouczek pominięty. Ogród zostaje otwarty.");
        Redraw(Now());
    }

    void AskHelp()
    {
        if (!GardenTutorial.AskHelp(garden.state)) return;
        garden.PersistTutorial();
        Redraw(Now());
    }

    void DismissArrow()
    {
        if (!GardenTutorial.DismissIdle(garden.state, Now())) return;
        garden.PersistTutorial();
        Redraw(Now());
    }

    void ConfirmSale()
    {
        if (garden == null) return;
        garden.ConfirmStallOffer();
        Redraw(Now());
    }

    void CancelSale()
    {
        if (garden == null) return;
        garden.CancelStallOffer();
        if (stall != null) stall.SetActive(false);
        Redraw(Now());
    }

    void OpenMarket()
    {
        if (garden == null) return;
        garden.BuyMapUnlock(GardenMapUnlocks.StallId);
        Redraw(Now());
    }

    void OpenParcel()
    {
        if (!GardenFirstDay.Open(garden.state, DateTime.Now)) return;
        garden.PersistTutorial();
        garden.Status("Od Pani Haliny: 3 nasiona stokrotki. Posadzisz je na wolnej rabatce.");
        Redraw(Now());
    }

    public void ChooseGiftPlot()
    {
        if (garden?.state?.tutorial == null) return;
        if (GardenTutorial.NotePlotChosen(garden.state, garden.state.tutorial.giftPlot, Now()))
        {
            garden.PersistTutorial();
            Redraw(Now());
        }
    }

    static double Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    static readonly Color Paper = new Color(0.957f, 0.898f, 0.776f, 1f);
    static readonly Color Ink = new Color(0.333f, 0.196f, 0.106f, 1f);
    static readonly Color InkGreen = new Color(0.231f, 0.416f, 0.141f, 1f);

    GameObject Card(Transform parent, string name, out Text body)
    {
        var card = new GameObject(name, typeof(RectTransform), typeof(Image));
        card.transform.SetParent(parent, false);
        Stretch((RectTransform)card.transform);
        card.GetComponent<Image>().color = new Color(0.36f, 0.24f, 0.16f, 0.35f);
        var panel = new GameObject("Karta", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(card.transform, false);
        var rect = (RectTransform)panel.transform;
        Position(rect, 0, 20, 460, 360);
        panel.GetComponent<Image>().color = Paper;
        body = Label(rect, "", 20, Ink);
        Position(body.rectTransform, 0, 70, 420, 180);
        card.SetActive(false);
        return card;
    }

    Button Button(Transform parent, string text, float x, float y, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        Position(rect, x, y, 148, 52);
        go.GetComponent<Image>().color = new Color(0.86f, 0.81f, 0.68f, 1f);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(action);
        var label = Label(rect, text, 18, Ink);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        return button;
    }

    Text Label(RectTransform parent, string text, int size, Color color)
    {
        var go = new GameObject(text == "" ? "Napis" : text, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.text = text;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    static void Position(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void OnDestroy()
    {
        if (root != null) Destroy(root);
    }
}
