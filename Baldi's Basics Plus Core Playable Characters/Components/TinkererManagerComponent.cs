using BepInEx;
using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.Registers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace BBP_Playables.Core;

public class TinkererManagerComponent : PlayableCharacterComponent
{
#if DEBUG
    internal const bool CreativeMode = true;
#endif
    internal Dictionary<TinkererScrapPart, int> partsInInv = new();
    private readonly Items wrenchEnum = EnumExtensions.GetFromExtendedName<Items>("TinkerneerWrench");

    private static readonly FieldInfo restoreItmsOnSpawn = AccessTools.DeclaredField(typeof(CoreGameManager), "restoreItemsOnSpawn");
    public override void Initialize()
    {
        base.Initialize();
        if (pm.GetPlayable().GetCurrentPlayable().name.ToLower().Replace(" ", "") == "thetinkerneer")
        {
            for (int i = 0; i < pm.itm.items.Length; i++)
            {
                if (pm.itm.items[i]?.itemType == wrenchEnum)
                {
                    pm.itm.LockSlot(i, true);
                    break;
                }
            }
        }
        if ((bool)restoreItmsOnSpawn.GetValue(CoreGameManager.Instance) || PlayableCharsPlugin.gameStarted)
            partsInInv = new(PlayableCharsPlugin.Instance.gameSave.partsInBackup);
    }

    protected override void Start()
    {
        base.Start();
        if (pm != null && pm.GetPlayable().GetCurrentPlayable().name.ToLower().Replace(" ", "") == "thetinkerneer")
        {
            for (int i = 0; i < pm.itm.items.Length; i++)
            {
                if (pm.itm.items[i]?.itemType == wrenchEnum)
                {
                    pm.itm.LockSlot(i, true);
                    break;
                }
            }
        }
    }

    public bool SalvageToInventory(Pickup pickup)
    {
        var storage = TinkererScrapPartMetaStorage.Instance;
        var scrapsToSalvage = new List<TinkererScrapPartMetaData>();
        scrapsToSalvage.AddRange(storage.FindAllByItems(false, pickup.item.itemType));
        var meta = pickup.item.GetMeta();
        if (meta != null)
            scrapsToSalvage.AddRange(storage.FindAllByMetaTags(false, meta.tags.ToArray()));
        if (scrapsToSalvage.Count != 0)
        {
            foreach (var salvaged in scrapsToSalvage)
            {
                if (!partsInInv.ContainsKey(salvaged.value))
                    partsInInv.Add(salvaged.value, 0);
                var calculated = partsInInv[salvaged.value];
                calculated += Mathf.CeilToInt(Mathf.Round((float)pickup.item.price / 250f) / (float)salvaged.value.maxCount);
                if (calculated > salvaged.value.maxCount)
                    calculated = salvaged.value.maxCount;
                partsInInv[salvaged.value] = calculated; // I don't think dictionaries can use += and other math operators for this.

                if (salvaged.value.scrappedSnd != null)
                    CoreGameManager.Instance.audMan.PlaySingle(salvaged.value.scrappedSnd, 1f / scrapsToSalvage.Count);
            }
            if (!pickup.repeatable)
            {
                pickup.AssignItem(CoreGameManager.Instance.NoneItem);
                pickup.Hide(true);
            }
            return true;
        }
        return false;
    }

    public bool IsInvalidSpot(Vector3 cellPos) => Physics.OverlapBox(cellPos, Vector3.one * 5f, default, LayerMask.GetMask("Default", "Block Raycast", "Windows")).ToList().Exists(s => s.gameObject.GetComponent<TinkerneerObject>() || s.gameObject.GetComponent<EnvironmentObject>() || s.gameObject.GetComponent<NavMeshObstacle>());
}

public class TinkererScrapPartMetaStorage
{
    private Dictionary<TinkererScrapPart, TinkererScrapPartMetaData> metas = new();
    public static TinkererScrapPartMetaStorage Instance => PlayableCharsPlugin.scrappartMetaStorage;
    public virtual void Add(TinkererScrapPartMetaData toAdd) => metas.Add(toAdd.value, toAdd);
    public TinkererScrapPartMetaData[] All() => metas.Values.ToArray();
    public TinkererScrapPartMetaData Find(Predicate<TinkererScrapPartMetaData> predicate) => FindAll(predicate).FirstOrDefault();
    public TinkererScrapPartMetaData[] FindAll(Predicate<TinkererScrapPartMetaData> predicate) => metas.Values.ToList().FindAll(predicate).Distinct().ToArray();
    public TinkererScrapPartMetaData[] FindAllWithTags(bool matchAll, params string[] tags) => FindAll(x =>
    {
        if (!matchAll)
        {
            foreach (string tag in tags)
            {
                if (x.tags.Contains(tag))
                    return true;
            }

            return false;
        }
        foreach (string tag in tags)
            if (!x.tags.Contains(tag))
                return false;

        return true;
    });
    public TinkererScrapPartMetaData Get(TinkererScrapPart key) => metas.GetValueSafe(key);
    public virtual bool Remove(TinkererScrapPart toRemove) => metas.Remove(toRemove);

    public TinkererScrapPartMetaData FindByItems(bool matchAll, params Items[] items) => Find(x =>
    {
        if (!matchAll)
        {
            foreach (var item in items)
            {
                if (x.TargetItems.Contains(item))
                    return true;
            }

            return false;
        }
        foreach (var item in items)
            if (!x.TargetItems.Contains(item))
                return false;

        return true;
    });
    public TinkererScrapPartMetaData[] FindAllByItems(bool matchAll, params Items[] items) => FindAll(x =>
    {
        if (!matchAll)
        {
            foreach (var item in items)
            {
                if (x.TargetItems.Contains(item))
                    return true;
            }

            return false;
        }
        foreach (var item in items)
            if (!x.TargetItems.Contains(item))
                return false;

        return true;
    });
    public TinkererScrapPartMetaData FindByMetaTags(bool matchAll, params string[] tags) => Find(x =>
    {
        if (!matchAll)
        {
            foreach (string tag in tags)
            {
                if (x.TargetTags.Contains(tag))
                    return true;
            }

            return false;
        }
        foreach (string tag in tags)
            if (!x.TargetTags.Contains(tag))
                return false;

        return true;
    });
    public TinkererScrapPartMetaData[] FindAllByMetaTags(bool matchAll, params string[] tags) => FindAll(x =>
    {
        if (!matchAll)
        {
            foreach (string tag in tags)
            {
                if (x.TargetTags.Contains(tag))
                    return true;
            }

            return false;
        }
        foreach (string tag in tags)
            if (!x.TargetTags.Contains(tag))
                return false;

        return true;
    });
}

public class TinkererScrapPartMetaData(PluginInfo _info, TinkererScrapPart scrap, params string[] tags) : IMetadata<TinkererScrapPart>
{
    public TinkererScrapPart value => scrap;
    public string[] TargetTags => scrap.specificTags.ToArray();
    public Items[] TargetItems => scrap.specificItems.ToArray();

    public PluginInfo info => _info;
    public HashSet<string> tags => _tags;
    HashSet<string> _tags = new HashSet<string>(tags);
}

public class TinkererCraftHUD : MonoBehaviour
{
    [SerializeField]
    internal RectTransform
        scrapInventoryPre, scrapCostPre, inventionPre,
        scrapCostContent, inventoryContent;
    [SerializeField] internal ScrollRect inventionsScrollRect;
    [SerializeField]
    internal TMP_Text
        inventionDesc, instructionsTxt;
    private List<RectTransform>
        scrapInventories = new(), scrapCosts = new(), inventions = new();
    private RectTransform SelectedInventionTransform => inventions[selection];
    private TinkerneerObject SelectedInventionObject => inventionsAvailable[selection];
    private ITM_TinkerneerWrench wrenchInstance;
    private TinkererManagerComponent managerInstance;
    private PlayerManager pm;
    private int selection;
    [SerializeField] internal TooltipController tooltipMan;
    private TinkerneerObject[] inventionsAvailable;
    [SerializeField] internal CursorInitiator cursorInit;

    internal static TinkererCraftHUD Instance { get; private set; }

    public void Initialize(TinkererManagerComponent man, ITM_TinkerneerWrench wrenchInst, List<TinkerneerObject> inventionsAvailable)
    {
        Instance = this;
        managerInstance = man;
        pm = man.GetComponent<PlayerManager>();
        instructionsTxt.text = $"{InputManager.Instance.GetInputButtonName("Interact", "InGame", false)} to Craft\n{InputManager.Instance.GetInputButtonName("Pause", "InGame", false)} to Stop\n{InputManager.Instance.GetInputButtonName("MapZoomNeg", "InGame", false)}/{InputManager.Instance.GetInputButtonName("MapZoomPos", "InGame", false)} to Switch Selection";
        wrenchInstance = wrenchInst;
        this.inventionsAvailable = inventionsAvailable.ToArray();
        foreach (var invention in inventionsAvailable)
        {
            var inventionObject = Instantiate(inventionPre, inventionsScrollRect.content);
            inventionObject.GetComponent<Image>().sprite = invention.craftHUDIcon;
            inventionObject.gameObject.name = invention.name;
            inventionObject.gameObject.SetActive(true);
            inventions.Add(inventionObject);
        }
        foreach (var scrap in managerInstance.partsInInv)
        {
            var scrapInv = Instantiate(scrapInventoryPre, inventoryContent);
            scrapInv.Find("Image").GetComponent<Image>().sprite = scrap.Key.sprIcon;
            scrapInv.GetComponentInChildren<TMP_Text>(true).text = $"{scrap.Value}X";
            var but = scrapInv.GetComponentInChildren<StandardMenuButton>(true);
            but.OnHighlight = new();
            but.OnHighlight.AddListener(() => tooltipMan.UpdateTooltip($"{LocalizationManager.Instance.GetLocalizedText(scrap.Key.nameKey)}\n\n{LocalizationManager.Instance.GetLocalizedText(scrap.Key.descKey)}"));
            but.OffHighlight = new();
            but.OffHighlight.AddListener(tooltipMan.CloseTooltip);
            scrapInv.gameObject.SetActive(true);
            scrapInventories.Add(scrapInv);
        }
        if (inventions.Count != 0)
            SwitchSelection();
        else
            inventionDesc.text = LocalizationManager.Instance.GetLocalizedText("TinkererCraftHUD_NoAvailableCrafts");
        CoreGameManager.Instance.disablePause = true;
    }

    private void Update()
    {
        if (wrenchInstance == null) return;
        if (InputManager.Instance.GetDigitalInput("Pause", true) || pm.Am.Multiplier == 0f)
            wrenchInstance.StopThinking(false);
        else if (inventions.Count != 0 && InputManager.Instance.GetDigitalInput("Interact", true))
        {
            var cell = pm.ec.CellFromPosition(pm.transform.position + CoreGameManager.Instance.GetCamera(pm.playerNumber).transform.forward * 5f);
            List<TinkererScrapPartCraftInfo> requiredItems = SelectedInventionObject.ScrapsRequiredToCraft.ToList();
            if (!wrenchInstance.HasRequiredItems(managerInstance, requiredItems) || !SelectedInventionObject.AppropriateLocation(cell, pm) ||
                (SelectedInventionObject.rm != RoomCategory.Null && SelectedInventionObject.rm != cell.room.category))
            {
                CoreGameManager.Instance.audMan.PlaySingle(wrenchInstance.errorMaybe);
                return;
            }
            wrenchInstance.Tinker(SelectedInventionObject, cell.CenterWorldPosition);
            return;
        }
        else if (inventions.Count != 0)
        {
            if (InputManager.Instance.GetDigitalInput("MapZoomNeg", true))
                SwitchSelection(-1);
            else if (InputManager.Instance.GetDigitalInput("MapZoomPos", true))
                SwitchSelection(1);
        }
    }

    private void SwitchSelection(int index = 0)
    {
        selection += index;
        if (selection < 0)
            selection = 0;
        else if (selection >= inventions.Count)
            selection = inventions.Count - 1;
        inventionsScrollRect.horizontalScrollbar.value = (float)selection / (float)inventions.Count;
        inventions.DoIf(i => i != SelectedInventionTransform, i => i.GetComponent<Image>().color = Color.gray - new Color(0f, 0f, 0f, .75f));
        SelectedInventionTransform.GetComponent<Image>().color = Color.white;
        inventionDesc.text = $"{LocalizationManager.Instance.GetLocalizedText(SelectedInventionObject.localName)}\n\n{LocalizationManager.Instance.GetLocalizedText(SelectedInventionObject.localDesc)}";
        for (int i = scrapCosts.Count - 1; i >= 0; i--)
            Destroy(scrapCosts[i].gameObject);
        scrapCosts.Clear();
        foreach (var scrapCost in SelectedInventionObject.ScrapsRequiredToCraft)
        {
            managerInstance.partsInInv.TryGetValue(scrapCost.scrappart, out int inInventory);
            var scrapCostInst = Instantiate(scrapCostPre, scrapCostContent);
            scrapCostInst.Find("Image").GetComponent<Image>().sprite = scrapCost.scrappart.sprIcon;
            scrapCostInst.GetComponentInChildren<TMP_Text>(true).text = $"{inInventory}/{scrapCost.craftamount}";
            if (inInventory < scrapCost.craftamount)
                scrapCostInst.GetComponentInChildren<TMP_Text>(true).color = Color.red;
            var but = scrapCostInst.GetComponentInChildren<StandardMenuButton>(true);
            but.OnHighlight = new();
            but.OnHighlight.AddListener(() => tooltipMan.UpdateTooltip($"{LocalizationManager.Instance.GetLocalizedText(scrapCost.scrappart.nameKey)}\n\n{LocalizationManager.Instance.GetLocalizedText(scrapCost.scrappart.descKey)}"));
            but.OffHighlight = new();
            but.OffHighlight.AddListener(tooltipMan.CloseTooltip);
            scrapCostInst.gameObject.SetActive(true);
            scrapCosts.Add(scrapCostInst);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (wrenchInstance != null)
            CoreGameManager.Instance.disablePause = false;
    }
}