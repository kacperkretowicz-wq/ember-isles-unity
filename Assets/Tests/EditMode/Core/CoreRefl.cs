using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // EditMode nie widzi Assembly-CSharp (jak w T13–T15), więc typy gry bierzemy przez refleksję.
    // Ten plik kompiluje się też poza Unity (szybka kontrola .NET), stąd brak zależności od UnityEngine.
    // Pola, metody i konstruktory są wyszukiwane raz na (typ, nazwa): symulator tygodnia woła je miliony razy, a w Mono
    // (Unity) GetMethods/GetParameters/GetField przy każdym wywołaniu robiły z 324 przebiegów T24 ponad 180 s jednego testu.
    public static class G
    {
        public const BindingFlags Inst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        public const BindingFlags Stat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        static readonly Dictionary<string, Type> Types = new Dictionary<string, Type>();
        static readonly Dictionary<(Type, string), MemberInfo> Members = new Dictionary<(Type, string), MemberInfo>();
        static readonly Dictionary<(Type, string, BindingFlags), Overload[]> Methods = new Dictionary<(Type, string, BindingFlags), Overload[]>();
        static readonly Dictionary<(Type, int), Overload[]> Constructors = new Dictionary<(Type, int), Overload[]>();

        // Metoda albo konstruktor z typami parametrów (ref/out jak typ elementu) — to, co sprawdza Fits.
        sealed class Overload
        {
            public readonly MethodBase Method; public readonly Type[] Parameters;
            public Overload(MethodBase method) { Method = method; Parameters = method.GetParameters().Select(p => p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType).ToArray(); }
        }

        public static Type T(string name)
        {
            if (Types.TryGetValue(name, out var cached)) return cached;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(name);
                if (type == null) continue;
                Types[name] = type;
                return type;
            }
            throw new AssertionException("Brak typu " + name);
        }

        // Jak Activator.CreateInstance: publiczny konstruktor. Gdy argumenty pasują dokładnie do jedynego konstruktora o tej liczbie
        // parametrów — wywołanie z pamięci; w innym razie (konwersje liczb, kilka kandydatów) wybiera Activator, jak dotąd.
        // Wyjątek konstruktora wychodzi w obu drogach jako TargetInvocationException.
        public static object New(string type, params object[] ctorArgs)
        {
            var created = T(type);
            if (ctorArgs.Length == 0) return Activator.CreateInstance(created, true);
            var key = (created, ctorArgs.Length);
            if (!Constructors.TryGetValue(key, out var ctors))
                Constructors[key] = ctors = created.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Where(c => c.GetParameters().Length == ctorArgs.Length).Select(c => new Overload(c)).ToArray();
            return ctors.Length == 1 && Fits(ctors[0].Parameters, ctorArgs) ? ((ConstructorInfo)ctors[0].Method).Invoke(ctorArgs) : Activator.CreateInstance(created, ctorArgs);
        }

        static MemberInfo Member(Type type, string name)
        {
            if (Members.TryGetValue((type, name), out var cached)) return cached;
            for (var t = type; t != null; t = t.BaseType)
            {
                var field = t.GetField(name, Inst | Stat | BindingFlags.DeclaredOnly);
                if (field != null) return Members[(type, name)] = field;
                var property = t.GetProperty(name, Inst | Stat | BindingFlags.DeclaredOnly);
                if (property != null) return Members[(type, name)] = property;
            }
            throw new AssertionException("Brak pola " + type.Name + "." + name);
        }

        static Overload[] Overloads(Type type, string method, BindingFlags flags)
        {
            var key = (type, method, flags);
            if (!Methods.TryGetValue(key, out var found))
                Methods[key] = found = type.GetMethods(flags).Where(m => m.Name == method).Select(m => new Overload(m)).ToArray();
            return found;
        }

        // Przeciążenie pasujące do argumentów; count = liczba dopasowań (wywołujący wymaga dokładnie jednego).
        static MethodInfo Match(Overload[] overloads, Func<Overload, bool> fits, out int count)
        {
            MethodInfo match = null; count = 0;
            foreach (var overload in overloads) if (fits(overload)) { match = (MethodInfo)overload.Method; count++; }
            return match;
        }

        public static object Get(object target, string name)
        {
            var member = Member(target.GetType(), name);
            return member is FieldInfo field ? field.GetValue(target) : ((PropertyInfo)member).GetValue(target);
        }

        public static TValue Get<TValue>(object target, string name) => (TValue)Get(target, name);

        public static void Set(object target, string name, object value)
        {
            var member = Member(target.GetType(), name);
            if (member is FieldInfo field) field.SetValue(target, value);
            else ((PropertyInfo)member).SetValue(target, value);
        }

        public static object StaticField(string type, string name)
        {
            var member = Member(T(type), name);
            return member is FieldInfo field ? field.GetValue(null) : ((PropertyInfo)member).GetValue(null);
        }

        static bool Fits(Type[] parameters, object[] args)
        {
            if (parameters.Length != args.Length) return false;
            for (int i = 0; i < args.Length; i++)
            {
                var type = parameters[i];
                if (args[i] == null) { if (type.IsValueType && Nullable.GetUnderlyingType(type) == null) return false; continue; }
                if (!type.IsInstanceOfType(args[i])) return false;
            }
            return true;
        }

        static object Invoke(MethodInfo method, object target, object[] args)
        {
            try { return method.Invoke(target, args); }
            catch (TargetInvocationException error) when (error.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }

        // Wywołanie statyczne. Przeciążenia rozróżniamy po typach argumentów.
        public static object Call(string type, string method, params object[] args)
        {
            var found = Match(Overloads(T(type), method, Stat), o => Fits(o.Parameters, args), out int count);
            if (count != 1) throw new AssertionException(type + "." + method + " pasuje " + count + " razy.");
            return Invoke(found, null, args);
        }

        public static object CallOn(object target, string method, params object[] args)
        {
            var found = Match(Overloads(target.GetType(), method, Inst), o => Fits(o.Parameters, args), out int count);
            if (count != 1) throw new AssertionException(target.GetType().Name + "." + method + " pasuje " + count + " razy.");
            return Invoke(found, target, args);
        }

        // Metody z parametrem out: zwraca wynik, a args zawiera wartości out.
        public static object CallOut(string type, string method, object[] args)
        {
            var found = Match(Overloads(T(type), method, Stat), o => o.Parameters.Length == args.Length, out int count);
            if (count != 1) throw new AssertionException(type + "." + method + " pasuje " + count + " razy.");
            try { return found.Invoke(null, args); }
            catch (TargetInvocationException error) when (error.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }

        public static Array Arr(string elementType, params object[] items)
        {
            var array = Array.CreateInstance(T(elementType), items.Length);
            for (int i = 0; i < items.Length; i++) array.SetValue(items[i], i);
            return array;
        }

        public static object[] Items(object array) => array == null ? new object[0] : ((IEnumerable)array).Cast<object>().ToArray();

        // Func<string, PlantRule> zbudowany z tabeli reguł. Nieznany gatunek daje null, jak RuleForSpecies.
        public sealed class RuleTable
        {
            readonly Dictionary<string, object> rules;
            public RuleTable(Dictionary<string, object> rules) { this.rules = rules; }
            public object Find(string id) => id != null && rules.TryGetValue(id, out var rule) ? rule : null;
        }

        public static Delegate RuleLookup(Dictionary<string, object> rules)
        {
            var ruleType = T("PlantRule");
            var funcType = typeof(Func<,>).MakeGenericType(typeof(string), ruleType);
            var species = Expression.Parameter(typeof(string), "species");
            var table = Expression.Constant(new RuleTable(rules));
            var body = Expression.Convert(Expression.Call(table, typeof(RuleTable).GetMethod("Find"), species), ruleType);
            return Expression.Lambda(funcType, body, species).Compile();
        }

        public static string Root
        {
            get
            {
#if UNITY_5_3_OR_NEWER
                return Path.GetDirectoryName(UnityEngine.Application.dataPath);
#else
                return Environment.GetEnvironmentVariable("OGRODEK_ROOT") ?? Directory.GetCurrentDirectory();
#endif
            }
        }

        public static string ProjectFile(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));
    }

    // Reguły gatunków. Source = dokładnie Assets/Data/GardenRulesSource.json (= plan i katalog sceny — sprawdza CoreDataContractTests).
    // All = to, czego używa gra: źródło po strojeniu T24 (GardenEconomyModel.Apply), jak NativeGarden.RuleForSpecies.
    public static class Rules
    {
        static Dictionary<string, object> source, all;
        static HashSet<string> catalog;

        public static Dictionary<string, object> Source
        {
            get
            {
                if (source != null) return source;
                string json = File.ReadAllText(G.ProjectFile("Assets/Data/GardenRulesSource.json"));
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
#if UNITY_5_3_OR_NEWER
                var collection = UnityEngine.JsonUtility.FromJson(json, G.T("RuleCollection"));
                foreach (var rule in G.Items(G.Get(collection, "rules"))) result[G.Get<string>(rule, "id")] = rule;
#else
                using (var document = System.Text.Json.JsonDocument.Parse(json))
                    foreach (var item in document.RootElement.GetProperty("rules").EnumerateArray())
                    {
                        var rule = G.New("PlantRule");
                        foreach (var property in item.EnumerateObject())
                        {
                            var field = rule.GetType().GetField(property.Name);
                            if (field == null) continue;
                            object value = field.FieldType == typeof(string) ? property.Value.GetString()
                                : field.FieldType == typeof(float) ? (object)(float)property.Value.GetDouble()
                                : field.FieldType == typeof(int) ? property.Value.GetInt32()
                                : field.FieldType == typeof(bool) ? (object)property.Value.GetBoolean() : null;
                            field.SetValue(rule, value);
                        }
                        result[G.Get<string>(rule, "id")] = rule;
                    }
#endif
                return source = result;
            }
        }

        public static Dictionary<string, object> All =>
            all ?? (all = Source.ToDictionary(pair => pair.Key, pair => G.Call("GardenEconomyModel", "Apply", pair.Value), StringComparer.Ordinal));

        // Gatunki z grafiką w katalogu sceny. Bez wpisu nie da się ich posadzić (NativeGarden.CanGrowSpecies).
        public static HashSet<string> CatalogIds
        {
            get
            {
                if (catalog != null) return catalog;
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var line in File.ReadAllLines(G.ProjectFile("Assets/Data/GardenSpeciesCatalog.asset")))
                {
                    string trimmed = line.Trim();
                    if (line.StartsWith("      id: ", StringComparison.Ordinal)) ids.Add(trimmed.Substring(4).Trim());
                }
                return catalog = ids;
            }
        }

        public static object Rule(string id) => All.TryGetValue(id, out var rule) ? rule : null;
        public static int Int(string id, string field) => G.Get<int>(Rule(id), field);
        public static float Float(string id, string field) => G.Get<float>(Rule(id), field);
        public static string Text(string id, string field) => G.Get<string>(Rule(id), field);

        public static object SourceRule(string id) => Source.TryGetValue(id, out var rule) ? rule : null;
        public static int SourceInt(string id, string field) => G.Get<int>(SourceRule(id), field);
        public static float SourceFloat(string id, string field) => G.Get<float>(SourceRule(id), field);
        public static string SourceText(string id, string field) => G.Get<string>(SourceRule(id), field);

        // Cała tabela jako Func<string, PlantRule> — tak gra przekazuje reguły do zegara, zbioru i straganu.
        public static Delegate Lookup() => G.RuleLookup(InCatalog(All));
        // To samo dla reguł sprzed T24 (symulacja „przed”, tryb Legacy).
        public static Delegate SourceLookup() => G.RuleLookup(InCatalog(Source));
        static Dictionary<string, object> InCatalog(Dictionary<string, object> rules) => CatalogIds.Count > 0
            ? rules.Where(pair => CatalogIds.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value)
            : rules;

        // NativeGarden.CanGrowSpecies bez sceny: reguła postępu gruntowa, wpis w katalogu i odkryty gatunek.
        public static bool CanGrow(object save, string species)
        {
            var unlock = G.Call("GardenProgressionRules", "Species", species);
            if (unlock == null || !G.Get<bool>(unlock, "supportedGround") || !CatalogIds.Contains(species)) return false;
            var unlocked = (string[])G.Get(save, "unlockedSpecies");
            return unlocked != null && Array.IndexOf(unlocked, species) >= 0;
        }
    }

    // Zapis gry budowany w testach. Wszystko przez prawdziwe typy z Assembly-CSharp.
    public static class Saves
    {
        public const double Now = 1_792_130_400_000d; // 16.10.2026 06:00 UTC (08:00 w Warszawie) — stała chwila, testy nie czytają zegara.

        public static object Plant(string species, bool planted = false, float growth = 0f, float moisture = 20f)
        {
            var plant = G.New("GardenPlantState");
            G.Set(plant, "species", species);
            G.Set(plant, "planted", planted);
            G.Set(plant, "growth", growth);
            G.Set(plant, "moisture", moisture);
            G.Set(plant, "plantedAtMs", 0d);
            return plant;
        }

        // Profil po decyzji 15.10 11:12: 6 pustych rabat, rabata prezentowa ze stokrotką.
        public static object EmptyStart(int beds = 6, double nowMs = Now)
        {
            var save = G.New("UnityGardenSave");
            var plants = new object[beds];
            string[] legacy = { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip" };
            for (int i = 0; i < beds; i++) plants[i] = Plant(i < legacy.Length ? legacy[i] : "daisy");
            G.Set(save, "plants", G.Arr("GardenPlantState", plants));
            G.Call("GardenTutorial", "PrepareEmptyStart", save, nowMs);
            G.Call("GardenCultivationClock", "Ensure", save, nowMs);
            return save;
        }

        public static object[] Plants(object save) => G.Items(G.Get(save, "plants"));
        public static object PlantAt(object save, int bed) => Plants(save)[bed];
        public static int Coins(object save) => G.Get<int>(save, "coins");
        public static object[] Stocks(object save) => G.Items(G.Get(save, "stock"));

        public static object Stock(object save, string species, bool create = false)
        {
            foreach (var stock in Stocks(save)) if (G.Get<string>(stock, "species") == species) return stock;
            if (!create) return null;
            var created = G.New("GardenStock");
            G.Set(created, "species", species);
            var list = Stocks(save).ToList();
            list.Add(created);
            G.Set(save, "stock", G.Arr("GardenStock", list.ToArray()));
            G.Call("GardenCropInventory", "Ensure", created);
            return created;
        }

        public static int Inventory(object save, string species) { var stock = Stock(save, species); return stock == null ? 0 : G.Get<int>(stock, "inventory"); }
        public static int Seeds(object save, string species) { var stock = Stock(save, species); return stock == null ? 0 : G.Get<int>(stock, "seeds"); }
        public static int TotalInventory(object save) => Stocks(save).Sum(stock => G.Get<int>(stock, "inventory"));
        public static int TotalSeeds(object save) => Stocks(save).Sum(stock => G.Get<int>(stock, "seeds"));

        public static void AddCrop(object save, string species, int count, string quality = "plain", double atMs = Now)
        {
            var stock = Stock(save, species, true);
            Assert.That((bool)G.Call("GardenCropInventory", "Add", stock, count, quality, null, atMs), Is.True);
        }

        public static int Points(object save) => (int)G.Call("GardenProgressionRules", "TotalPoints", save);
        public static int Level(object save) => G.Get<int>(G.Call("GardenProgressionRules", "Wisdom", Points(save)), "level");

        public static object Care(string operationId, string reason, int bed, double nowMs = Now) =>
            G.New("GardenCareCallback", operationId, reason, bed, true, nowMs);

        public static object Accept(object save, int bed, string reason, string operationId = null, double nowMs = Now)
        {
            var plant = PlantAt(save, bed);
            return G.Call("GardenActionCommit", "Accept", save, plant, Rules.Rule(G.Get<string>(plant, "species")), Care(operationId, reason, bed, nowMs));
        }
    }
}
