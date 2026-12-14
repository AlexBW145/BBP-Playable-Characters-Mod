using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace BBP_Playables.Core;

public class ITM_TinkererUnlock : Item
{
    [SerializeField] internal ItemObject wrench;
    public override bool Use(PlayerManager pm)
    {
        PlayableCharsPlugin.Instance.gameSave.diplomaWrenchBoosted = true;
        if (pm.gameObject.GetComponent<TinkererManagerComponent>() == null)
            pm.gameObject.AddComponent<TinkererManagerComponent>().Initialize();
        return true;
    }
    public override void PostUse(PlayerManager pm)
    {
        if (pm.itm.InventoryFull() && pm.pc.clickedThisFrame?.GetComponent<Pickup>() != null)
            pm.itm.AddItem(wrench, pm.pc.clickedThisFrame.GetComponent<Pickup>());
        else
            pm.itm.AddItem(wrench);
        Destroy(gameObject);
    }
}

public class ITM_TinkerneerWrench : Item
{
    [SerializeField] internal SoundObject[] tinkerneeringSnds;
    [SerializeField] internal SoundObject errorMaybe;
    internal static readonly Dictionary<string, TinkerneerObject> TinkerneerObjectsPre = new Dictionary<string, TinkerneerObject>();
    [SerializeField] internal Canvas hudPre;
    private List<TinkerneerObject> availableTinkers = new List<TinkerneerObject>();
    private Vector3 cellPos;
    public override bool Use(PlayerManager pm)
    {
        this.pm = pm;
        var manager = pm.GetComponent<TinkererManagerComponent>();
        if (manager == null)
        {
            CoreGameManager.Instance.audMan.PlaySingle(errorMaybe);
            Destroy(gameObject);
            return false;
        }
        if (Physics.Raycast(pm.transform.position, CoreGameManager.Instance.GetCamera(pm.playerNumber).transform.forward, out var hit, pm.pc.Reach, pm.pc.ClickLayers))
        {
            Pickup pickup = hit.transform.GetComponent<Pickup>();
            if (pickup != null && pickup.free && pickup.transform.GetComponentInParent<StorageLocker>() == null)
            {
                if (!manager.SalvageToInventory(pickup))
                    CoreGameManager.Instance.audMan.PlaySingle(errorMaybe);
                else if (pickup.showDescription)
                    CoreGameManager.Instance.GetHud(pm.playerNumber).CloseTooltip();
                Destroy(gameObject);
                return false;
            }
        }
        var cell = pm.ec.CellFromPosition(pm.transform.position + CoreGameManager.Instance.GetCamera(pm.playerNumber).transform.forward * 5f);
        hudPre.GetComponentInChildren<TextMeshProUGUI>().text = "Inventions:";
        if (cell != null && Physics.Raycast(pm.transform.position, cell.CenterWorldPosition - pm.transform.position, pm.ec.MaxRaycast, LayerMask.GetMask("Default", "Block Raycast", "Windows")))
        {
            cellPos = cell.CenterWorldPosition;
            if (!Physics.OverlapBox(cellPos, Vector3.one * 5f).ToList().Exists(s => s.gameObject.GetComponent<TinkerneerObject>() || s.gameObject.GetComponent<EnvironmentObject>() || s.gameObject.GetComponent<NavMeshObstacle>()))
            {
                foreach (var tinkerobject in TinkerneerObjectsPre)
                {
                    List<TinkererScrapPartCraftInfo> requiredItems = tinkerobject.Value.requiredItems.ToList();
                    if (!HasRequiredItems(manager, requiredItems) || !tinkerobject.Value.AppropriateLocation(cell, pm) ||
                        (tinkerobject.Value.rm != RoomCategory.Null && tinkerobject.Value.rm != cell.room.category))
                        continue;
                    availableTinkers.Add(tinkerobject.Value);
                    hudPre.GetComponentInChildren<TextMeshProUGUI>().text += ("\n({0}) " + tinkerobject.Value.name).Replace("{0}", availableTinkers.Count <= 9 ? InputManager.Instance.GetInputButtonName("Item" + availableTinkers.Count, "InGame", false) : "OUT OF REACH!");
                }
                if (availableTinkers.Count > 0)
                {
                    hudPre.worldCamera = CoreGameManager.Instance.GetCamera(pm.playerNumber).canvasCam;
                    hudPre.gameObject.SetActive(true);
                    CoreGameManager.Instance.Pause(false);
                    return false;
                }
            }
        }
        CoreGameManager.Instance.audMan.PlaySingle(errorMaybe);
        Destroy(gameObject);
        return false;
    }

    [Obsolete("No longer used", true)] private bool TinkerneerExclusive(TinkerneerObject tinkerobject) => throw new MethodAccessException($"{nameof(TinkerneerExclusive)} is no longer used!"); //(PlrPlayableCharacterVars.GetLocalPlayable()?.GetCurrentPlayable().name.ToLower().Replace(" ", "") == "thetinkerneer" && tinkerobject.tinkerneerCharExclusive) || !tinkerobject.tinkerneerCharExclusive;

    [Obsolete("No longer used", true)]
    private bool HasRequiredItems(List<ItemObject> items)
    {
        foreach (var item in pm.itm.items)
            if (items.Contains(item))
                items.Remove(item);
        return items.Count <= 0;
    }

    private bool HasRequiredItems(TinkererManagerComponent man, List<TinkererScrapPartCraftInfo> items)
    {
        foreach (var item in items)
        {
            if (man.partsInInv.ContainsKey(item.scrappart))
            {
                var count = man.partsInInv[item.scrappart];
                if (!(count >= item.craftamount))
                    return false;
                continue;
            }
            return false;
        }
        return true;
    }

    public void Tinker(TinkerneerObject tinkerobject, Vector3 pos)
    {
        CoreGameManager.Instance.audMan.PlayRandomAudio(tinkerneeringSnds);
        Instantiate(tinkerobject.gameObject, pos, tinkerobject.transform.rotation, pm.ec.transform).GetComponent<TinkerneerObject>().Create(pm.itm);
#if false
        List<ItemObject> itemsToTakeAway = tinkerobject.requiredItems.ToList(); // So that multiple items of the same won't be taken away.
        foreach (var item in pm.itm.items)
            if (itemsToTakeAway.Contains(item))
            {
                pm.itm.RemoveItem(pm.itm.items.ToList().FindIndex(x => x == item));
                itemsToTakeAway.Remove(item);
            }
#else
        var scrapsToUseUp = tinkerobject.requiredItems.ToList(); // So that multiple items of the same won't be taken away.
        var man = pm.GetComponent<TinkererManagerComponent>();
        foreach (var scrap in scrapsToUseUp)
            if (man.partsInInv.ContainsKey(scrap.scrappart))
            {
                man.partsInInv[scrap.scrappart] -= scrap.craftamount;
                if (man.partsInInv[scrap.scrappart] < 0)
                    man.partsInInv.Remove(scrap.scrappart);
            }
#endif
        StopThinking(false);
    }

    private void StopThinking(bool error = true)
    {
        Time.timeScale = 1f;
        CoreGameManager.Instance.Pause(false);
        Destroy(gameObject);
        if (error) CoreGameManager.Instance.audMan.PlaySingle(errorMaybe);
    }

    private void Update()
    {
        if (availableTinkers.Count > 0)
        {
            if (CoreGameManager.Instance.GetCamera(pm.playerNumber).camCom.cullingMask == 0
                || CoreGameManager.Instance.GetCamera(pm.playerNumber).billboardCam.cullingMask == 0
                || CoreGameManager.Instance.GetCamera(pm.playerNumber).canvasCam.cullingMask == 0)
                CoreGameManager.Instance.GetCamera(pm.playerNumber).StopRendering(false);
            else if (!CoreGameManager.Instance.Paused && gameObject.activeSelf)
                StopThinking();
            for (int i = 0; i < availableTinkers.Count; i++)
            {
                if (InputManager.Instance.GetDigitalInput("Item" + (i + 1), true))
                    Tinker(availableTinkers[i], cellPos);
            }
        }
    }
}

public abstract class TinkerneerObject : MonoBehaviour
{
    public TinkererScrapPartCraftInfo[] requiredItems = [];
    public string localName = "", localDesc = "";
    public RoomCategory rm = RoomCategory.Null;
    protected internal BepInEx.PluginInfo Info;

    public abstract void Create(ItemManager itm);

    public virtual bool AppropriateLocation(Cell cell, PlayerManager pm) => !cell.Null;
}

/// <summary>
/// Used by <see cref="TinkerneerObject"/> for crafting and deploying instance invention objects.
/// </summary>
/// <param name="part"> The scrap part that is used up for crafting (If <paramref name="amount"/> is satisfied by the inventory's current salvaged scrap count)</param>
/// <param name="amount">The set number of required scrap parts to use up</param>
[Serializable]
public class TinkererScrapPartCraftInfo(TinkererScrapPart part, int amount)
{
    public TinkererScrapPart scrappart = part;
    public int craftamount = amount;
}

/// <summary>
/// Scrap Object used for Tinkerer's Inventions
/// </summary>
public class TinkererScrapPart : ScriptableObject
{
    public string
        nameKey = "ScrpPart_Default",
        descKey = "ScrpPartDesc_Default";
    public Sprite sprIcon;
    public SoundObject scrappedSnd;
    public int maxCount = int.MaxValue;

    public List<Items> specificItems = new();
    public List<string> specificTags = new();
}