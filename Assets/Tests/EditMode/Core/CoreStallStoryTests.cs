#if UNITY_5_3_OR_NEWER
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ogrodek.Tests.Core
{
    // T14: potwierdzona partia w panelu straganu (NativeGarden.ConfirmStallOffer → GardenStallDemand.ConfirmLot → GardenStall.ConfirmPending)
    // liczy się do zadania „sell” rozdziału 2 („Bukiet na sprzedaż”) tak samo jak przycisk „Sprzedaj” (NativeGarden.SellInventory).
    // Prawdziwy NativeGarden i GardenStory z księgą Assets/Data/GardenStoryBook.asset (nieaktywny obiekt, jak test zgodności).
    public class CoreStallStoryTests
    {
        static object Bed(GameObject parent, int index, string species)
        {
            var root = new GameObject("rabata-" + index);
            root.transform.SetParent(parent.transform, false);
            var soil = new GameObject("ziemia").AddComponent<SpriteRenderer>();
            soil.transform.SetParent(root.transform, false);
            var bed = G.New("GardenBed");
            G.Set(bed, "root", root.transform);
            G.Set(bed, "soil", soil);
            G.Set(bed, "flowers", new SpriteRenderer[0]);
            G.Set(bed, "phases", new Sprite[4]);
            G.Set(bed, "rule", Rules.Rule(species));
            return bed;
        }

        [Test]
        public void PanelSaleCountsForTheSecondChapterLikeTheSellButton()
        {
            var state = Saves.EmptyStart();
            var story = G.New("GardenStoryState");
            G.Set(story, "chapter", 1);
            G.Set(state, "story", story);
            Saves.AddCrop(state, "tulip", 12);
            // Plac targowy odblokowany (wczesne odblokowanie z mapy, Kacper 16.10 22:39) — inaczej w kolejce nie ma klientów.
            G.Call("GardenMapUnlocks", "Ensure", state);
            var stall = G.New("GardenMapPurchase");
            G.Set(stall, "id", "stragan"); G.Set(stall, "atMs", Saves.Now - 3600000d); G.Set(stall, "coins", 10);
            G.Set(G.Get(state, "map"), "bought", G.Arr("GardenMapPurchase", stall));
            var go = new GameObject("t14-sell");
            go.SetActive(false);
            try
            {
                var garden = (Behaviour)go.AddComponent(G.T("NativeGarden"));
                var teller = (Behaviour)go.AddComponent(G.T("GardenStory"));
                G.Set(teller, "garden", garden);
                G.Set(teller, "book", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenStoryBook.asset"));
                G.Set(garden, "story", teller);
                G.Set(garden, "state", state);
                G.Set(garden, "speciesCatalog", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenSpeciesCatalog.asset"));
                var plants = Saves.Plants(state);
                var beds = Array.CreateInstance(G.T("GardenBed"), plants.Length);
                for (int i = 0; i < plants.Length; i++) beds.SetValue(Bed(go, i, G.Get<string>(plants[i], "species")), i);
                G.Set(garden, "beds", beds);
                G.CallOn(teller, "Ensure");

                var chapter = G.Get(teller, "Current");
                Assert.That(G.Get<string>(chapter, "id"), Is.EqualTo("first_coins"), "rozdział 2: Bukiet na sprzedaż");
                var tasks = G.Items(G.Get(chapter, "tasks"));
                int sell = Array.FindIndex(tasks, task => G.Get<string>(task, "kind") == "sell");
                Assert.That((sell >= 0, G.Get<int>(tasks[sell], "count")), Is.EqualTo((true, 60)));
                int Progress() => ((int[])G.Get(story, "progress"))[sell];

                // Panel straganu: partia 10 tulipanów (5 monet) dla klienta z kolejki, potwierdzenie w grze.
                var open = G.Call("GardenStallDemand", "OpenLot", state, Rules.Rule("tulip"), "plain", null, 10, Saves.Now, G.StaticField("GardenStallTuning", "Default"));
                Assert.That(G.Get<bool>(open, "ready"), Is.True, G.Get<string>(open, "message"));
                G.CallOn(garden, "ConfirmStallOffer");
                Assert.That((Saves.Coins(state), Saves.Inventory(state, "tulip")), Is.EqualTo((170, 2)));
                Assert.That(Progress(), Is.EqualTo(50), "T14: potwierdzona partia zapisuje „sell” = zapłacone monety");
                Assert.That(G.Get<string>(garden, "LastStatus"), Does.StartWith("Sprzedano 10 sztuk za 50 monet."));

                // Ponowne potwierdzenie tej samej partii nie płaci i nie liczy się drugi raz.
                G.CallOn(garden, "ConfirmStallOffer");
                Assert.That((Saves.Coins(state), Progress()), Is.EqualTo((170, 50)));

                // Przycisk „Sprzedaj”: drugi klient kupuje pozostałe 2 tulipany; zadanie dochodzi do 60.
                bool ignored = LogAssert.ignoreFailingMessages;
                try { LogAssert.ignoreFailingMessages = true; G.CallOn(garden, "SellInventory"); }
                finally { LogAssert.ignoreFailingMessages = ignored; }
                Assert.That((Saves.Coins(state), Saves.Inventory(state, "tulip"), Progress()), Is.EqualTo((180, 0, 60)));
                Assert.That((bool)G.Get(teller, "CanClaim"), Is.False, "rozdział 2 wymaga jeszcze 4 zbiorów i 8 rabat — sama sprzedaż go nie zamyka");

                // Pusta kolejka: nic nie sprzedano i nic nie zapisano.
                Saves.AddCrop(state, "tulip", 3);
                G.CallOn(garden, "SellInventory");
                Assert.That((Saves.Coins(state), Saves.Inventory(state, "tulip"), Progress()), Is.EqualTo((180, 3, 60)));
                Assert.That(G.Get<string>(garden, "LastStatus"), Does.StartWith("W kolejce nie ma teraz klientów."));

                // Kolejka obsługiwana automatycznie (Kacper 16.10 22:36; w grze NativeGarden.Update co 2 s): w samouczku nie sprzedaje,
                // po samouczku nowi klienci kupują sami i sprzedaż liczy się do „sell” jak przycisk.
                var stallSave = G.Get(state, "stall");
                G.Set(stallSave, "buyers", -1); // kolejka pełna (jak po powrocie do gry)
                Assert.That((bool)G.Call("GardenTutorial", "Active", state), Is.True, "zapis z samouczkiem w toku");
                Assert.That((bool)G.CallOn(garden, "ServeStallQueue"), Is.False, "w samouczku kolejka czeka");
                Assert.That(Saves.Inventory(state, "tulip"), Is.EqualTo(3));
                G.Set(G.Get(state, "tutorial"), "step", "done");
                bool served;
                try { LogAssert.ignoreFailingMessages = true; served = (bool)G.CallOn(garden, "ServeStallQueue"); }
                finally { LogAssert.ignoreFailingMessages = ignored; }
                Assert.That(served, Is.True);
                Assert.That((Saves.Coins(state), Saves.Inventory(state, "tulip"), Progress()), Is.EqualTo((195, 0, 60)), "3 tulipany po 5 monet; zadanie już pełne");
                Assert.That(G.Get<string>(garden, "LastStatus"), Is.EqualTo("Klienci kupili 3 sztuki za 15 monet."), "drugi klient czeka w kolejce na kolejne plony");
                Assert.That((bool)G.CallOn(garden, "ServeStallQueue"), Is.False, "pusty koszyk: nic do sprzedania");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
#endif
