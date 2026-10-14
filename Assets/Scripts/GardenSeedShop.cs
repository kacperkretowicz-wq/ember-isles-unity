using UnityEngine;

public class GardenSeedShop : MonoBehaviour
{
    public NativeGarden garden;
    public GameObject content;
    public UnityEngine.UI.Button[] cards;
    public UnityEngine.UI.Text[] stockLabels,priceLabels;
    public UnityEngine.UI.Image[] priceBadges;
    public UnityEngine.UI.Text message;
    public string[] speciesIds;
    public UnityEngine.UI.Text[] nameLabels;
    UnityEngine.UI.Button[] boundCards;UnityEngine.Events.UnityAction[] handlers;
    public bool IsOpen {get;private set;}
    void Awake()=>RebindCards();
    public void RebindCards(){if(boundCards!=null)for(int i=0;i<boundCards.Length;i++)if(boundCards[i])boundCards[i].onClick.RemoveListener(handlers[i]);boundCards=(UnityEngine.UI.Button[])cards.Clone();handlers=new UnityEngine.Events.UnityAction[cards.Length];for(int i=0;i<cards.Length;i++){int index=i;handlers[i]=()=>Buy(index);cards[i].onClick.AddListener(handlers[i]);}}
    public void Apply(int tab){IsOpen=tab==0;content.SetActive(IsOpen);garden.dialogue.enabled=!IsOpen;if(IsOpen){message.text="Dotknij karty, aby kupić 1 paczkę nasion.";Refresh();}}
    public string SpeciesAt(int index)=>speciesIds!=null&&index<speciesIds.Length?speciesIds[index]:garden.beds[index].rule.id;
    public void Refresh(){if(garden.state?.plants==null)return;for(int i=0;i<cards.Length;i++){string species=SpeciesAt(i);var rule=garden.RuleForSpecies(species);if(rule==null)continue;bool grow=garden.CanGrowSpecies(species);bool allowed=grow&&garden.state.coins>=rule.seedPrice&&garden.SeedCount(species)<int.MaxValue;cards[i].interactable=allowed;if(nameLabels!=null&&i<nameLabels.Length&&nameLabels[i])nameLabels[i].text=garden.SpeciesName(species);stockLabels[i].text=grow?"Masz: "+garden.SeedCount(species):garden.SpeciesUnlockHint(species);priceLabels[i].text=rule.seedPrice==0?"Za darmo":"Kup · "+rule.seedPrice;priceBadges[i].color=allowed?new Color(.70f,.82f,.46f):new Color(.80f,.80f,.72f);}}
    public void Buy(int index){string species=SpeciesAt(index);if(garden.BuySeedsForSpecies(species))message.text="Kupiono: "+garden.RuleForSpecies(species).name+". Nasiona są w koszyku.";else message.text="Brakuje monet na te nasiona.";Refresh();}
}
