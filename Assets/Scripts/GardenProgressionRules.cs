using System;
using System.Collections.Generic;

[Serializable] public sealed class GardenProgressionState
{
    public bool initialized;
    public int celebrated;
    public string[] harvestedSpecies = Array.Empty<string>();
    // Tempo odkryć (T24, Kacper 16.10 23:40 pkt 5–6): chwila ostatniego odkrycia gatunku i ile gatunków odkryto w tej chwili.
    // Stary zapis bez tych pól = 0 i 0: kolejne odkrycie może przyjść od razu.
    public double speciesAtMs;
    public int speciesInMoment;
}

public readonly struct GardenWisdomLevel
{
    public readonly int level,points;
    public readonly string title;
    public GardenWisdomLevel(int level,int points,string title){this.level=level;this.points=points;this.title=title;}
}

public readonly struct GardenWisdomInfo
{
    public readonly int level,points,currentLevelPoints,nextLevelPoints;
    public readonly string title;
    public readonly float progress;
    public GardenWisdomInfo(GardenWisdomLevel current,int points,int next){level=current.level;this.points=points;title=current.title;currentLevelPoints=current.points;nextLevelPoints=next;progress=next<0?1:(float)Math.Max(0,Math.Min(1,(points-current.points)/(double)(next-current.points)));}
}

public sealed class GardenSpeciesUnlock
{
    public readonly string id,name,group;
    public readonly int harvests,level,dewPrice;
    public readonly bool greenhouse,storyOnly,supportedGround;
    public GardenSpeciesUnlock(string id,string name,string group,int harvests,int level,bool greenhouse,int dew,bool storyOnly,bool supported){this.id=id;this.name=name;this.group=group;this.harvests=harvests;this.level=level;this.greenhouse=greenhouse;dewPrice=dew;this.storyOnly=storyOnly;supportedGround=supported;}
}

public sealed class GardenProgressionChange
{
    public int fromLevel,level,coins;
    public string[] species=Array.Empty<string>(),giftSpecies=Array.Empty<string>();
    public bool rewardPending;
    public bool LeveledUp=>level>fromLevel;
    public bool Changed=>LeveledUp||species.Length>0;
}

/// <summary>Pure source progression, restricted to the 30 existing outdoor coin crops. Never adds plot objects.</summary>
public static class GardenProgressionRules
{
    public static int TotalPoints(UnityGardenSave save)=>(int)Math.Min(int.MaxValue,Math.Max(0L,save?.wisdom??0)+Math.Max(0L,save?.carePoints??0));
    public static GardenWisdomInfo Wisdom(int points)
    {
        points=Math.Max(0,points);var levels=GardenProgressionSourceData.Levels;int index=0;
        while(index+1<levels.Length&&points>=levels[index+1].points)index++;
        return new GardenWisdomInfo(levels[index],points,index+1<levels.Length?levels[index+1].points:-1);
    }
    public static GardenSpeciesUnlock Species(string id){foreach(var rule in GardenProgressionSourceData.Species)if(rule.id==id)return rule;return null;}
    // Warunek, którego gra używa: plan po strojeniu T24 (GardenEconomyModel). Species() zostaje surowym źródłem.
    public static GardenSpeciesUnlock EffectiveSpecies(string id)=>GardenEconomyModel.Unlock(Species(id));
    public static bool Eligible(GardenSpeciesUnlock rule,int harvests,int level)=>rule!=null&&!rule.storyOnly&&rule.harvests<900&&(harvests>=rule.harvests||rule.level>1&&level>=rule.level);
    // Punkty źródła JS (przed T24). Gra liczy dziś Mądrość ze zbioru przez GardenEconomyModel.HarvestWisdom.
    public static int HarvestPoints(string rarity)=>rarity=="mythic"?25:rarity=="exotic"?14:rarity=="rare"?8:4;
    public static string Gift(int level)=>level switch{2=>"basil",4=>"zinnia",6=>"bellflower",8=>"carnation",10=>"sage",12=>"lucky_bamboo",14=>"fig",16=>"sapphire_iris",18=>"silver_edelweiss",20=>"tree_of_life",_=>null};
    public static void Ensure(UnityGardenSave save)
    {
        if(save==null)throw new ArgumentNullException(nameof(save));
        if(save.progression==null||!save.progression.initialized)
        {
            // Source legacy policy: previous levels are acknowledged, not paid a second time.
            save.progression=new GardenProgressionState{initialized=true,celebrated=Wisdom(TotalPoints(save)).level};
        }
        save.progression.harvestedSpecies??=Array.Empty<string>();
        if(save.unlockedSpecies==null||save.unlockedSpecies.Length==0)save.unlockedSpecies=new[]{"rose","daisy","sunflower","lavender","pansy","tulip"};
    }
    public static void RecordHarvest(UnityGardenSave save,string species)
    {
        Ensure(save);if(string.IsNullOrWhiteSpace(species)||Array.IndexOf(save.progression.harvestedSpecies,species)>=0)return;
        var list=new List<string>(save.progression.harvestedSpecies){species};save.progression.harvestedSpecies=list.ToArray();
    }
    // ---------- tempo odkryć gatunków (T24, Kacper 16.10 23:40 pkt 5–6) ----------
    // W jednej chwili (tej samej minucie zegara) gra odkrywa najwyżej MaxSpeciesAtOnce nowych gatunków. Gatunki, które spełniły już warunek
    // („zbiory ALBO stopień”), czekają w kolejce w kolejności planu: z kolejki wychodzi SpeciesFromQueue gatunek na chwilę i najwcześniej
    // SpeciesGapMinutes po poprzednim odkryciu (arch §8 „Tempo”: jedna nowość co 10–15 min; ta sama przerwa co cel Haliny).
    // Gatunek z prezentu awansu (Gift) odkrywa się razem z awansem, bez czekania — sadzonka z prezentu od razu daje się posadzić.
    // Razem: z kolejki 1 + prezent 1 = najwyżej 2 nowe gatunki naraz, także po długiej przerwie (offline zbiory przekraczają kilka progów).
    public const int MaxSpeciesAtOnce = 2, SpeciesFromQueue = 1;
    public const double SpeciesGapMinutes = 10;
    // Awans to i tak chwila z nowością: otwiera też kolejkę odkryć (bez czekania na przerwę), żeby odkrycie nie robiło osobnej chwili
    // kilka minut obok awansu. Gracz ze startem wg planu (sama stokrotka) miał inaczej 15 chwil w 3 h (cel 8–14).
    public const bool LevelUpOpensQueue = true;
    const double MomentMs = 60000;

    // Gatunki z prezentów awansów od stopnia from (wyłącznie) do to (włącznie).
    static List<string> GiftsBetween(int from,int to){var gifts=new List<string>();for(int level=Math.Max(1,from)+1;level<=to;level++){string gift=Gift(level);if(gift!=null)gifts.Add(gift);}return gifts;}

    /// <summary>Które z gotowych do odkrycia gatunków odkryć teraz. eligible = kolejka (kolejność wyjścia), wynik w tej samej kolejności.
    /// Bez poprawnego zegara (NaN) — wszystkie: sam katalog, jak dawniej (testy, dowody, migracje). Zapisuje chwilę odkrycia w save.progression.</summary>
    public static List<string> PaceDiscoveries(GardenProgressionState progression,List<string> eligible,ICollection<string> gifts,double nowMs)=>PaceDiscoveries(progression,eligible,gifts,nowMs,false);
    public static List<string> PaceDiscoveries(GardenProgressionState progression,List<string> eligible,ICollection<string> gifts,double nowMs,bool levelUp)
    {
        if(eligible==null||eligible.Count==0)return new List<string>();
        if(progression==null||double.IsNaN(nowMs)||double.IsInfinity(nowMs)||nowMs<0)return new List<string>(eligible);
        // Cofnięty zegar nie wydłuża czekania: chwila odkrycia „z przyszłości” liczy się od teraz.
        if(progression.speciesAtMs>nowMs){progression.speciesAtMs=nowMs;progression.speciesInMoment=0;}
        bool sameMoment=progression.speciesInMoment>0&&nowMs-progression.speciesAtMs<MomentMs;
        int used=sameMoment?Math.Max(0,progression.speciesInMoment):0;
        bool gapPassed=progression.speciesInMoment<=0||nowMs-progression.speciesAtMs>=SpeciesGapMinutes*60000d||levelUp&&LevelUpOpensQueue;
        var picked=new List<string>();
        foreach(var id in eligible)if(gifts!=null&&gifts.Contains(id)&&used+picked.Count<MaxSpeciesAtOnce)picked.Add(id);
        if(gapPassed){int queue=0;foreach(var id in eligible){if(queue>=SpeciesFromQueue||used+picked.Count>=MaxSpeciesAtOnce)break;if(picked.Contains(id))continue;picked.Add(id);queue++;}}
        if(picked.Count==0)return picked;
        if(sameMoment)progression.speciesInMoment=used+picked.Count;else{progression.speciesAtMs=nowMs;progression.speciesInMoment=picked.Count;}
        // Kolejność kolejki (eligible), niezależnie od tego, czy gatunek przyszedł z prezentu czy z kolejki.
        var ordered=new List<string>();foreach(var id in eligible)if(picked.Contains(id))ordered.Add(id);return ordered;
    }

    /// <summary>Ile gatunków czeka w kolejce odkryć (spełniły warunek, ale tempo odkryć jeszcze ich nie pokazało).</summary>
    public static int WaitingDiscoveries(UnityGardenSave save)
    {
        Ensure(save);var info=Wisdom(TotalPoints(save));int waiting=0;
        foreach(var source in GardenProgressionSourceData.Species){var rule=GardenEconomyModel.Unlock(source);if(rule.supportedGround&&Array.IndexOf(save.unlockedSpecies,rule.id)<0&&Eligible(rule,save.harvests,info.level))waiting++;}
        return waiting;
    }

    // Bez zegara: odkrywa wszystkie gotowe gatunki naraz (katalog, testy reguł, dowody). Gra woła wersję z zegarem.
    public static GardenProgressionChange Advance(UnityGardenSave save)=>Advance(save,double.NaN);
    public static GardenProgressionChange Advance(UnityGardenSave save,double nowMs)
    {
        Ensure(save);var info=Wisdom(TotalPoints(save));var result=new GardenProgressionChange{fromLevel=save.progression.celebrated,level=info.level};
        var unlocked=new List<string>(save.unlockedSpecies);var ready=new List<(GardenSpeciesUnlock rule,int index)>();int index=0;
        foreach(var source in GardenProgressionSourceData.Species){var rule=GardenEconomyModel.Unlock(source);if(rule.supportedGround&&!unlocked.Contains(rule.id)&&Eligible(rule,save.harvests,info.level))ready.Add((rule,index));index++;}
        var fresh=new List<string>();
        if(double.IsNaN(nowMs)){foreach(var item in ready)fresh.Add(item.rule.id);}
        else
        {
            // Kolejka odkryć w kolejności planu (MODEL_EKONOMII §5: próg zbiorów, potem stopień) — kto wcześniej spełnił warunek, wcześniej wychodzi.
            ready.Sort((a,b)=>a.rule.harvests!=b.rule.harvests?a.rule.harvests.CompareTo(b.rule.harvests):a.rule.level!=b.rule.level?a.rule.level.CompareTo(b.rule.level):a.index.CompareTo(b.index));
            var queue=new List<string>();foreach(var item in ready)queue.Add(item.rule.id);
            fresh=PaceDiscoveries(save.progression,queue,GiftsBetween(save.progression.celebrated,info.level),nowMs,info.level>save.progression.celebrated);
        }
        unlocked.AddRange(fresh);
        save.unlockedSpecies=unlocked.ToArray();result.species=fresh.ToArray();
        if(info.level<=save.progression.celebrated){result.level=result.fromLevel;return result;}
        long bonus=0;for(int level=save.progression.celebrated+1;level<=info.level;level++)bonus+=level*5;
        if(bonus>(long)int.MaxValue-save.coins){result.level=result.fromLevel;result.rewardPending=true;return result;}
        for(int level=save.progression.celebrated+1;level<=info.level;level++){string gift=Gift(level);if(gift==null)continue;foreach(var existing in save.stock??Array.Empty<GardenStock>())if(existing.species==gift&&existing.seeds==int.MaxValue){result.level=result.fromLevel;result.rewardPending=true;return result;}}
        GardenCropInventory.Ensure(save);var gifts=new List<string>();
        for(int level=save.progression.celebrated+1;level<=info.level;level++)
        {
            string gift=Gift(level);if(gift==null)continue;GardenStock stock=null;foreach(var existing in save.stock)if(existing.species==gift){stock=existing;break;}
            if(stock==null){stock=new GardenStock{species=gift,lots=Array.Empty<GardenCropLot>(),lotsInitialized=true};Array.Resize(ref save.stock,save.stock.Length+1);save.stock[^1]=stock;}
            stock.seeds++;gifts.Add(gift);
        }
        save.progression.celebrated=info.level;save.coins+=(int)bonus;result.coins=(int)bonus;result.giftSpecies=gifts.ToArray();return result;
    }
}
