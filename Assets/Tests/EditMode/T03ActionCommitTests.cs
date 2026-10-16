using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// The EditMode assembly cannot reference the predefined Assembly-CSharp assembly.
// These tests reach the garden types through that loaded assembly.
public class T03ActionCommitTests
{
    const string ScenePath = "Assets/Scenes/MojOgrodekSprite.unity";
    const double Now = 1720000000000d;
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public;
    const BindingFlags Static = BindingFlags.Static | BindingFlags.Public;
    Scene previous, isolated;
    bool addedScene;
    string sceneHash;

    [SetUp]
    public void SetUp()
    {
        TypeOf("GardenMotion").GetField("Reduced", Static).SetValue(null, false);
        sceneHash = Hash(ProjectFile(ScenePath));
        previous = SceneManager.GetActiveScene();
        // Preview scenes cannot be made active. Batch mode also refuses an additive
        // scene next to an unsaved untitled scene, so that case replaces it.
        // An opened garden file stays loaded; the test objects go to an additive scene.
        bool untitled = !previous.IsValid() || !previous.isLoaded || string.IsNullOrEmpty(previous.path);
        if (untitled)
        {
            isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            addedScene = false;
        }
        else
        {
            isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            addedScene = true;
            SceneManager.SetActiveScene(isolated);
        }
    }

    [TearDown]
    public void TearDown()
    {
        TypeOf("GardenMotion").GetField("Reduced", Static).SetValue(null, false);
        if (addedScene)
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (isolated.IsValid() && isolated.isLoaded) EditorSceneManager.CloseScene(isolated, true);
        }
        else if (isolated.IsValid())
        {
            foreach (var root in isolated.GetRootGameObjects())
                UnityEngine.Object.DestroyImmediate(root);
        }
        Assert.That(Hash(ProjectFile(ScenePath)), Is.EqualTo(sceneHash));
    }

    [Test]
    public void WaterAndHarvestCommitWithoutAnAvatarObject()
    {
        Assert.That(TypeOf("GardenCultivationRules").GetField("WaterDose", Static).GetValue(null), Is.EqualTo(30d));
        Assert.That(File.ReadAllText(ProjectFile("Assets/Scripts/GardenCultivationRules.cs")), Does.Contain("WaterDose = 30"));
        Assert.That(File.ReadAllText(ProjectFile("Assets/Scripts/NativeGarden.cs")), Does.Not.Contain("Idziesz podlać"));
        Assert.That(File.ReadAllText(ProjectFile("Assets/Scripts/CozyPlayerWork.cs")), Does.Not.Contain("Idziesz podlać"));

        var garden = NewGarden();
        var work = EmptyWork(garden);
        int expected = ExpectedYield(garden);
        var water = Call(garden, "ReceiveCareCallback", null, "water", 0, false);
        var harvest = Call(garden, "ReceiveCareCallback", null, "harvest", 0, false);
        var plant = Plant(garden);

        Assert.That(Field(garden, "cozyPlayerWork"), Is.Null);
        Assert.That(garden.GetComponent(TypeOf("CozyPlayerWork")), Is.Null);
        Assert.That(garden.GetComponentInChildren(TypeOf("CozyLayeredCharacter"), true), Is.Null);
        Assert.That(Field(work, "character"), Is.Null);
        Assert.That(Prop(work, "CanPresent"), Is.False);
        Assert.That(Prop(work, "Running"), Is.False);
        Assert.That(Field(water, "committed"), Is.True);
        Assert.That(Field(water, "reducedMotion"), Is.False);
        Assert.That(Field(plant, "moisture"), Is.EqualTo(70f));
        Assert.That(Field(plant, "watered"), Is.EqualTo(1));
        Assert.That(Field(harvest, "committed"), Is.True);
        Assert.That(Field(harvest, "itemDelta"), Is.EqualTo(expected));
        Assert.That(Call(garden, "InventoryCount", "rose"), Is.EqualTo(expected));
        Assert.That(Field(harvest, "operationId"), Is.Not.EqualTo(Field(harvest, "sourceCycleId").ToString()));
        Assert.That(Field(harvest, "sourceCycleId"), Is.EqualTo(11L));
        Assert.That(Prop(garden, "LastStatus") as string ?? "", Does.Not.Contain("Idziesz"));
    }

    [Test]
    public void TenRepeatedCallbacksProduceOneResult()
    {
        var garden = NewGarden();
        int expected = ExpectedYield(garden);
        var water = Call(garden, "ReceiveCareCallback", "one-pour", "water", 0, false);
        int waterReplays = 0;
        for (int i = 0; i < 9; i++)
            if (!(bool)Field(Call(garden, "ReceiveCareCallback", "one-pour", "water", 0, false), "committed")) waterReplays++;
        var harvest = Call(garden, "ReceiveCareCallback", null, "harvest", 0, false);
        int harvestReplays = 0;
        for (int i = 0; i < 9; i++)
            if ((bool)Field(Call(garden, "ReceiveCareCallback", "harvest-replay-" + i, "harvest", 0, false), "duplicate")) harvestReplays++;

        var save = Field(garden, "state");
        var plant = Plant(garden);
        Assert.That(waterReplays, Is.EqualTo(9));
        Assert.That(harvestReplays, Is.EqualTo(9));
        Assert.That(Field(plant, "moisture"), Is.EqualTo(70f));
        Assert.That(Field(plant, "watered"), Is.EqualTo(1));
        // Punkty dodane raz za jedno podlanie i jeden zbiór. T24: wartości z GardenEconomyModel (przed T24: 2 + 4).
        var model = TypeOf("GardenEconomyModel");
        int wisdom = (int)model.GetField("WaterWisdom").GetValue(null) + (int)model.GetMethod("HarvestWisdom").Invoke(null, new[] { Field(Bed(garden), "rule") });
        Assert.That(Field(save, "carePoints"), Is.EqualTo(wisdom));
        Assert.That(Prop(garden, "CompletedActions"), Is.EqualTo(2));
        Assert.That(Field(save, "harvests"), Is.EqualTo(1));
        Assert.That(Call(garden, "InventoryCount", "rose"), Is.EqualTo(expected));
        Assert.That(CountActions(save, "water", null), Is.EqualTo(1));
        Assert.That(CountActions(save, "harvest", 11L), Is.EqualTo(1));

        var copy = JsonUtility.FromJson(JsonUtility.ToJson(save), save.GetType());
        var rule = Field(Bed(garden), "rule");
        var copyPlant = ((Array)Field(copy, "plants")).GetValue(0);
        var replayWater = Accept(copy, copyPlant, rule, (string)Field(water, "operationId"), "water");
        var replayHarvest = Accept(copy, copyPlant, rule, (string)Field(harvest, "operationId"), "harvest");
        Assert.That(Field(replayWater, "duplicate"), Is.True);
        Assert.That(Field(replayHarvest, "duplicate"), Is.True);
        Assert.That(Field(copyPlant, "moisture"), Is.EqualTo(70f));
        Assert.That(CropCount(copy, "rose"), Is.EqualTo(expected));
    }

    [Test]
    public void CancelAfterCommitKeepsTheHarvest()
    {
        var rule = Rose();
        var save = Save(rule);
        var plant = ((Array)Field(save, "plants")).GetValue(0);
        var first = Accept(save, plant, rule, null, "harvest");
        int count = CropCount(save, "rose");
        Assert.That(Field(first, "committed"), Is.True);
        Assert.That(count, Is.EqualTo(Field(first, "itemDelta")));
        var record = ((Array)Field(save, "acceptedActions")).GetValue(0);
        Assert.That(Field(record, "presentation"), Is.EqualTo("pending"));
        TypeOf("GardenActionCommit").GetMethod("CancelPresentation", Static).Invoke(null, new[] { save, Field(first, "operationId") });
        Assert.That(Field(record, "presentation"), Is.EqualTo("cancelled"));
        Assert.That(Field(record, "committed"), Is.True);
        Assert.That(CropCount(save, "rose"), Is.EqualTo(count));
        for (int i = 0; i < 9; i++)
            Assert.That(Field(Accept(save, plant, rule, "po-przerwaniu-" + i, "harvest"), "duplicate"), Is.True);
        Assert.That(CropCount(save, "rose"), Is.EqualTo(count));
        Assert.That(Field(plant, "cycles"), Is.EqualTo(1));

        var garden = NewGarden();
        var committed = Call(garden, "ReceiveCareCallback", null, "harvest", 0, false);
        int kept = (int)Call(garden, "InventoryCount", "rose");
        Call(garden, "CancelPresentation");
        Assert.That(Field(committed, "committed"), Is.True);
        Assert.That(Call(garden, "InventoryCount", "rose"), Is.EqualTo(kept));
        Assert.That(Field(FindAction(Field(garden, "state"), (string)Field(committed, "operationId")), "committed"), Is.True);
        Assert.That(Field(Call(garden, "ReceiveCareCallback", "po-commicie", "harvest", 0, false), "duplicate"), Is.True);
        Assert.That(Call(garden, "InventoryCount", "rose"), Is.EqualTo(kept));
    }

    [Test]
    public void ReducedMotionStillCommits()
    {
        var garden = NewGarden();
        int expected = ExpectedYield(garden);
        TypeOf("GardenMotion").GetField("Reduced", Static).SetValue(null, true);
        Call(garden, "WaterSelected");
        var water = Prop(garden, "LastAction");
        Assert.That(Field(water, "committed"), Is.True);
        Assert.That(Field(water, "reducedMotion"), Is.True);
        Assert.That(Field(Plant(garden), "moisture"), Is.EqualTo(70f));
        Assert.That(Prop(garden, "IsWorking"), Is.False);
        int dose = (int)(double)TypeOf("GardenCultivationRules").GetField("WaterDose", Static).GetValue(null);
        Assert.That(Prop(garden, "LastStatus") as string, Does.Contain("+" + dose));
        Assert.That(Prop(garden, "LastStatus") as string, Does.Not.Contain("Idziesz"));
        Assert.That(Field(FindAction(Field(garden, "state"), (string)Field(water, "operationId")), "presentation"), Is.EqualTo("finished"));

        Call(garden, "HarvestSelected");
        var harvest = Prop(garden, "LastAction");
        Assert.That(Field(harvest, "committed"), Is.True);
        Assert.That(Field(harvest, "reducedMotion"), Is.True);
        Assert.That(Field(harvest, "itemDelta"), Is.EqualTo(expected));
        Assert.That(Call(garden, "InventoryCount", "rose"), Is.EqualTo(expected));
        Assert.That(Prop(garden, "IsWorking"), Is.False);
        Assert.That(Field(Field(garden, "state"), "harvests"), Is.EqualTo(1));
    }

    [Test]
    public void ReloadedPendingWaterDoesNotLockTheNextPour()
    {
        var rule = Rose();
        var save = Save(rule);
        var plant = ((Array)Field(save, "plants")).GetValue(0);
        var first = Accept(save, plant, rule, null, "water");
        Assert.That(Field(first, "committed"), Is.True);
        Assert.That(Field(((Array)Field(save, "acceptedActions")).GetValue(0), "presentation"), Is.EqualTo("pending"));
        var copy = JsonUtility.FromJson(JsonUtility.ToJson(save), save.GetType());
        TypeOf("GardenActionCommit").GetMethod("CancelPending", Static).Invoke(null, new[] { copy });
        var copyPlant = ((Array)Field(copy, "plants")).GetValue(0);
        Assert.That(Field(((Array)Field(copy, "acceptedActions")).GetValue(0), "committed"), Is.True);
        Assert.That(Field(((Array)Field(copy, "acceptedActions")).GetValue(0), "presentation"), Is.EqualTo("cancelled"));
        var again = Accept(copy, copyPlant, rule, null, "water");
        Assert.That(Field(again, "committed"), Is.True);
        Assert.That(Field(again, "duplicate"), Is.False);
        Assert.That(Field(copyPlant, "moisture"), Is.EqualTo(100f));
        Assert.That(Field(copyPlant, "watered"), Is.EqualTo(2));
    }

    static Component NewGarden()
    {
        var host = new GameObject("T03 ogród");
        host.SetActive(false);
        var garden = host.AddComponent(TypeOf("NativeGarden"));
        var rule = Rose();
        var beds = Array.CreateInstance(TypeOf("GardenBed"), 1);
        var bed = Activator.CreateInstance(TypeOf("GardenBed"));
        Set(bed, "rule", rule);
        beds.SetValue(bed, 0);
        Set(garden, "beds", beds);
        Set(garden, "state", Save(rule));
        return garden;
    }

    static Component EmptyWork(Component garden)
    {
        var host = new GameObject("T03 bez postaci");
        host.SetActive(false);
        var work = host.AddComponent(TypeOf("CozyPlayerWork"));
        Set(work, "garden", garden);
        host.SetActive(true);
        return work;
    }

    static object Rose()
    {
        var rule = Activator.CreateInstance(TypeOf("PlantRule"));
        Set(rule, "id", "rose");
        Set(rule, "name", "Róża");
        Set(rule, "family", "flower");
        Set(rule, "rarity", "common");
        Set(rule, "moistureMin", 20f);
        Set(rule, "moistureMax", 80f);
        Set(rule, "tolerance", 14f);
        Set(rule, "yieldMin", 2);
        Set(rule, "yieldMax", 4);
        Set(rule, "productPrice", 8);
        Set(rule, "seedPrice", 12);
        Set(rule, "growMinutes", 15f);
        return rule;
    }

    static object Save(object rule)
    {
        var save = Activator.CreateInstance(TypeOf("UnityGardenSave"));
        Set(save, "seed", (uint)31051987);
        Set(save, "nextPlantCycleId", 12L);
        Set(save, "nextCareOperation", 1L);
        Set(save, "stock", Array.CreateInstance(TypeOf("GardenStock"), 0));
        var plants = Array.CreateInstance(TypeOf("GardenPlantState"), 1);
        var plant = Activator.CreateInstance(TypeOf("GardenPlantState"));
        Set(plant, "species", Field(rule, "id"));
        Set(plant, "planted", true);
        Set(plant, "growth", 1f);
        Set(plant, "moisture", 40f);
        Set(plant, "cycleId", 11L);
        Set(plant, "careTracked", true);
        Set(plant, "watered", 0);
        plants.SetValue(plant, 0);
        Set(save, "plants", plants);
        return save;
    }

    static object Accept(object save, object plant, object rule, string operationId, string reason)
    {
        var callback = Activator.CreateInstance(TypeOf("GardenCareCallback"), operationId, reason, 0, false, Now);
        return TypeOf("GardenActionCommit").GetMethod("Accept", Static).Invoke(null, new[] { save, plant, rule, callback });
    }

    static int ExpectedYield(Component garden)
    {
        var plant = Plant(garden);
        var rule = Field(Bed(garden), "rule");
        var save = Field(garden, "state");
        double tolerance = (float)Field(rule, "tolerance");
        double stressTotal = (double)Field(plant, "stressTotal");
        double stress = (bool)Field(plant, "careTracked") ? stressTotal : Math.Max(stressTotal, tolerance / 2.0 + 1);
        var crop = TypeOf("GardenCultivationRules").GetMethod("RollHarvest", Static).Invoke(null, new object[]
        {
            Field(save, "seed"), Field(plant, "cycleId"), Field(rule, "yieldMin"), Field(rule, "yieldMax"),
            tolerance, stress, Field(plant, "weak"), Field(plant, "nibbled"), false, Field(plant, "hardened")
        });
        return (int)Field(crop, "count");
    }

    static int CropCount(object save, string species)
    {
        var stock = Field(save, "stock") as Array;
        if (stock == null) return 0;
        foreach (var item in stock)
            if (item != null && (string)Field(item, "species") == species) return (int)Field(item, "inventory");
        return 0;
    }

    static int CountActions(object save, string reason, long? cycleId)
    {
        var actions = Field(save, "acceptedActions") as Array;
        if (actions == null) return 0;
        int count = 0;
        foreach (var action in actions)
        {
            if (action == null || (string)Field(action, "reason") != reason) continue;
            if (cycleId.HasValue && (long)Field(action, "sourceCycleId") != cycleId.Value) continue;
            count++;
        }
        return count;
    }

    static object FindAction(object save, string operationId)
    {
        foreach (var action in (Array)Field(save, "acceptedActions"))
            if (action != null && (string)Field(action, "operationId") == operationId) return action;
        return null;
    }

    static object Plant(Component garden) => ((Array)Field(Field(garden, "state"), "plants")).GetValue(0);
    static object Bed(Component garden) => ((Array)Field(garden, "beds")).GetValue(0);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Instance).Invoke(target, args);
    static object Field(object target, string name) => target.GetType().GetField(name, Instance | Static).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Instance).SetValue(target, value);
    static object Prop(object target, string name) => target.GetType().GetProperty(name, Instance).GetValue(target);

    static Type TypeOf(string name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new AssertionException("Brak typu " + name);
    }

    static string ProjectFile(string assetPath)
    {
        if (File.Exists(assetPath)) return assetPath;
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
    }

    static string Hash(string path)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
    }
}
