using BepInEx;
using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.Registers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BBP_Playables.Core;

public class TinkererManagerComponent : PlayableCharacterComponent
{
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
                calculated += Mathf.CeilToInt((float)pickup.item.value / (float)salvaged.value.maxCount);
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