using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// EditMode cannot reference Assembly-CSharp. These tests reach the rules by name.
public class T03SoilMoistureTests
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public;
    const BindingFlags Static = BindingFlags.Static | BindingFlags.Public;
    const double Now = 1720000000000d;

    [Test]
    public void SoilColorDarkensWithMoistureAndFloodTurnsBlue()
    {
        Assert.That(Number("OverwaterAbove"), Is.EqualTo(100d));
        Assert.That(Number("MoistureCeiling"), Is.EqualTo(160d));
        Assert.That(Number("WaterDose"), Is.EqualTo(30d));
        double[] levels = { 0d, 20d, 40d, 70d, 90d, 100d, 130d, 160d };
        double previous = 2;
        for (int i = 0; i < levels.Length; i++)
        {
            double luma = Luma(Look(levels[i], 30));
            Assert.That(luma, Is.LessThan(previous), "moisture " + levels[i]);
            previous = luma;
        }
        Assert.That(Band(0, 30), Is.EqualTo("sucha"));
        Assert.That(Band(20, 30), Is.EqualTo("sucha"));
        Assert.That(Band(50, 30), Is.EqualTo("wilgotna"));
        Assert.That(Band(90, 30), Is.EqualTo("mokra"));
        Assert.That(Band(100, 30), Is.EqualTo("mokra"));
        Assert.That(Band(130, 30), Is.EqualTo("przelana"));
        Assert.That(Luma(Look(40, 30)), Is.LessThan(Luma(Look(30, 30))));
        var dry = Look(0, 30);
        Assert.That(Field(dry, "red"), Is.EqualTo(1d));
        Assert.That(Field(dry, "green"), Is.EqualTo(1d));
        Assert.That(Field(dry, "blue"), Is.EqualTo(1d));
        var flood = Look(160, 30);
        Assert.That((double)Field(flood, "blue"), Is.GreaterThan((double)Field(flood, "red")));
        Assert.That((double)Field(Look(100, 30), "red"), Is.GreaterThan((double)Field(Look(100, 30), "blue")));

        var host = new GameObject("T03 ziemia");
        try
        {
            var renderer = host.AddComponent<SpriteRenderer>();
            var tint = host.AddComponent(TypeOf("GardenBedSoilTint"));
            Set(tint, "soil", renderer);
            Call(tint, "Apply", 130d, 30d);
            var look = Look(130d, 30d);
            Assert.That(renderer.color.r, Is.EqualTo((float)(double)Field(look, "red")).Within(.0001f));
            Assert.That(renderer.color.g, Is.EqualTo((float)(double)Field(look, "green")).Within(.0001f));
            Assert.That(renderer.color.b, Is.EqualTo((float)(double)Field(look, "blue")).Within(.0001f));
            Assert.That(renderer.color.a, Is.EqualTo(1f));
            TypeOf("GardenBedSoilTint").GetMethod("Paint", Static).Invoke(null, new object[] { null, 10d, 30d });
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void WateringCanCrossTheFloodLineAndTheNextPourWaits()
    {
        var full = Pour(70d, 80d);
        Assert.That(Field(full, "ok"), Is.True);
        Assert.That(Field(full, "after"), Is.EqualTo(100d));
        Assert.That(Flooded(100d), Is.False);

        var crossed = Pour(80d, 80d);
        Assert.That(Field(crossed, "ok"), Is.True);
        Assert.That(Field(crossed, "after"), Is.EqualTo(110d));
        Assert.That(Flooded(110d), Is.True);

        // A low comfort max used to refuse this pour. It can now cross into flood.
        var lowMax = Pour(75d, 45d);
        Assert.That(Field(lowMax, "ok"), Is.True);
        Assert.That(Field(lowMax, "after"), Is.EqualTo(105d));
        Assert.That(Flooded((double)Field(lowMax, "after")), Is.True);

        var again = Pour(110d, 80d);
        Assert.That(Field(again, "ok"), Is.False);
        Assert.That(Field(again, "reason"), Is.EqualTo("flooded"));
        Assert.That(Field(again, "after"), Is.EqualTo(110d));
        var empty = TypeOf("GardenCultivationRules").GetMethod("WaterPlot", Static).Invoke(null, new object[] { false, false, 40d, 80d, false, false });
        Assert.That(Field(empty, "reason"), Is.EqualTo("empty"));
    }

    [Test]
    public void FloodSlowsGrowthUntilDryingLiftsItAndLightensTheSoil()
    {
        double calm = Growth(50d);
        double wet = Growth(95d);
        double flooded = Growth(120d);
        double atLine = Growth(100d);
        Assert.That(flooded, Is.LessThan(wet));
        Assert.That(wet, Is.LessThan(calm));
        Assert.That(atLine, Is.GreaterThan(flooded));
        Assert.That(Number("FloodGrowth"), Is.EqualTo(.05d));

        double moisture = 140d;
        double luma = Luma(Look(moisture, 30d));
        Assert.That(Band(moisture, 30d), Is.EqualTo("przelana"));
        int steps = 0;
        while (Flooded(moisture))
        {
            double next = Dry(moisture, 1d);
            Assert.That(next, Is.LessThan(moisture));
            double lighter = Luma(Look(next, 30d));
            Assert.That(lighter, Is.GreaterThan(luma));
            moisture = next;
            luma = lighter;
            steps++;
            Assert.That(steps, Is.LessThan(48));
        }
        Assert.That(steps, Is.GreaterThan(0));
        Assert.That(Band(moisture, 30d), Is.Not.EqualTo("przelana"));
        Assert.That(Growth(moisture), Is.GreaterThan(Growth(140d)));
    }

    [Test]
    public void FloodedPourNamesTheBedAndSaysSoInPolish()
    {
        var garden = NewGarden(40f, 80f);
        try
        {
            var water = Call(garden, "ReceiveCareCallback", null, "water", 0, true);
            Assert.That(Field(water, "committed"), Is.True);
            Assert.That(Field(water, "bed"), Is.EqualTo(0));
            Assert.That(Field(Plant(garden), "moisture"), Is.EqualTo(70f));
            Assert.That(Prop(garden, "LastStatus") as string, Does.Contain("+30"));
            Assert.That(Prop(garden, "LastStatus") as string, Does.Not.Contain("Przelana"));
            var replay = Call(garden, "ReceiveCareCallback", Field(water, "operationId"), "water", 0, true);
            Assert.That(Field(replay, "duplicate"), Is.True);
            Assert.That(Field(replay, "bed"), Is.EqualTo(0));

            Set(Plant(garden), "moisture", 80f);
            var flood = Call(garden, "ReceiveCareCallback", null, "water", 0, true);
            Assert.That(Field(flood, "committed"), Is.True);
            Assert.That(Field(flood, "bed"), Is.EqualTo(0));
            Assert.That(Field(Plant(garden), "moisture"), Is.EqualTo(110f));
            Assert.That(Prop(garden, "LastStatus") as string, Does.Contain((string)Text("FloodStatus")));
            Assert.That(Text("FloodStatus"), Does.Contain("Przelana"));
            Assert.That(Text("FloodStatus"), Does.Contain("wolniej"));
            Assert.That(Text("FloodCare"), Is.EqualTo("Przelana ziemia · rośnie wolniej"));

            var missing = Call(garden, "ReceiveCareCallback", null, "water", -1, true);
            Assert.That(Field(missing, "rejected"), Is.True);
            Assert.That(Field(missing, "bed"), Is.EqualTo(-1));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(garden.gameObject);
        }
    }

    static object Pour(double moisture, double hi) =>
        TypeOf("GardenCultivationRules").GetMethod("WaterPlot", Static).Invoke(null, new object[] { true, false, moisture, hi, false, false });

    static bool Flooded(double moisture) =>
        (bool)TypeOf("GardenCultivationRules").GetMethod("IsFlooded", Static).Invoke(null, new object[] { moisture });

    static object Look(double moisture, double dryBelow) =>
        TypeOf("GardenCultivationRules").GetMethod("SoilLookFor", Static).Invoke(null, new object[] { moisture, dryBelow });

    static string Band(double moisture, double dryBelow) => (string)Field(Look(moisture, dryBelow), "band");

    static double Luma(object look) =>
        (double)Field(look, "red") * .3 + (double)Field(look, "green") * .59 + (double)Field(look, "blue") * .11;

    static double Growth(double moisture)
    {
        var weather = Activator.CreateInstance(TypeOf("GardenCultivationRules").GetNestedType("Weather"), 18d, 0d, 8d, 45d);
        return (double)TypeOf("GardenCultivationRules").GetMethod("GrowthRate", Static).Invoke(null, new object[]
        {
            moisture, 20d, 80d, "half", weather, false, false, false, null, null, null, false, false, false, null
        });
    }

    static double Dry(double moisture, double hours)
    {
        var weather = Activator.CreateInstance(TypeOf("GardenCultivationRules").GetNestedType("Weather"), 18d, 0d, 8d, 45d);
        var step = TypeOf("GardenCultivationRules").GetMethod("StepMoisture", Static).Invoke(null, new object[]
        {
            moisture, 10d, weather, 12d, hours, false, false, false, null
        });
        return (double)Field(step, "moisture");
    }

    static Component NewGarden(float moisture, float moistureMax)
    {
        var host = new GameObject("T03 podlewanie");
        host.SetActive(false);
        var garden = host.AddComponent(TypeOf("NativeGarden"));
        var rule = Activator.CreateInstance(TypeOf("PlantRule"));
        Set(rule, "id", "rose");
        Set(rule, "name", "Róża");
        Set(rule, "family", "flower");
        Set(rule, "moistureMin", 20f);
        Set(rule, "moistureMax", moistureMax);
        Set(rule, "tolerance", 14f);
        Set(rule, "yieldMin", 2);
        Set(rule, "yieldMax", 4);
        Set(rule, "growMinutes", 15f);
        var beds = Array.CreateInstance(TypeOf("GardenBed"), 1);
        var bed = Activator.CreateInstance(TypeOf("GardenBed"));
        Set(bed, "rule", rule);
        beds.SetValue(bed, 0);
        Set(garden, "beds", beds);
        var save = Activator.CreateInstance(TypeOf("UnityGardenSave"));
        Set(save, "seed", (uint)31051987);
        Set(save, "nextPlantCycleId", 12L);
        Set(save, "nextCareOperation", 1L);
        Set(save, "stock", Array.CreateInstance(TypeOf("GardenStock"), 0));
        var plants = Array.CreateInstance(TypeOf("GardenPlantState"), 1);
        var plant = Activator.CreateInstance(TypeOf("GardenPlantState"));
        Set(plant, "species", "rose");
        Set(plant, "planted", true);
        Set(plant, "growth", .4f);
        Set(plant, "moisture", moisture);
        Set(plant, "cycleId", 11L);
        Set(plant, "careTracked", true);
        plants.SetValue(plant, 0);
        Set(save, "plants", plants);
        Set(garden, "state", save);
        return garden;
    }

    static object Plant(Component garden) => ((Array)Field(Field(garden, "state"), "plants")).GetValue(0);
    static double Number(string name) => (double)TypeOf("GardenCultivationRules").GetField(name, Static).GetValue(null);
    static string Text(string name) => (string)TypeOf("GardenCultivationRules").GetField(name, Static).GetValue(null);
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
}
