using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.Components;
using MTM101BaldAPI.PlusExtensions;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BBP_Playables.Core;

public class ITM_BackpackerBackpack : Item
{
    public override bool Use(PlayerManager pm)
    {
        BackpackerBackpack backpack = pm.gameObject.GetComponent<BackpackerBackpack>();
        if (backpack != null)
            backpack.Open();
        Destroy(gameObject);
        return false;
    }
}

[RequireComponent(typeof(PlayerManager), typeof(ItemManager), typeof(PlayerMovement))]
public class BackpackerBackpack : PlayableCharacterComponent
{
    private ValueModifier modifier = new ValueModifier(1f);
    private Items backpackEnum;
    protected override void Start()
    {
        base.Start();
        if (pm != null)
        {
            pm.itm.LockSlot(pm.itm.maxItem, true); // Is it locking??
            items[pm.itm.maxItem] = PlayableCharsPlugin.assetMan.Get<ItemObject>("BackpackOpen");
            pm.GetMovementStatModifier().AddModifier("walkSpeed", modifier);
            pm.GetMovementStatModifier().AddModifier("runSpeed", modifier);
        }
    }
    private static readonly FieldInfo 
        restoreItmsOnSpawn = AccessTools.DeclaredField(typeof(CoreGameManager), "restoreItemsOnSpawn"),
        _slotLocked = AccessTools.DeclaredField(typeof(ItemManager), "slotLocked");
    public override void Initialize()
    {
        base.Initialize();
        backpackEnum = EnumExtensions.GetFromExtendedName<Items>("BackpackerBackpack");
        for (int i = 0; i < items.Length; i++)
            if (items[i] == null)
                items[i] = pm.itm.nothing;
        pm.itm.SetItem(PlayableCharsPlugin.assetMan.Get<ItemObject>("BackpackClosed"), pm.itm.maxItem);
        pm.itm.LockSlot(pm.itm.maxItem, true);

        AchievementTracker.Instance?.RegisterAction(AchievementTrack);
    }

    public void RestoreItems()
    {
        for (int i = 0; i < PlayableCharsPlugin.Instance.gameSave.backpackerBackup.Length; i++)
            items[i] = PlayableCharsPlugin.Instance.gameSave.backpackerBackup[i];
    }

    private bool open = false;
    public ItemObject[] items = new ItemObject[9];
    public void Open()
    {
        if (pm == null) return;
        open = !open;
        ItemObject[] prevItems = pm.itm.items;
        pm.itm.items = items;
        items = prevItems;
        pm.itm.UpdateItems();
        if (open)
        {
            CoreGameManager.Instance.audMan.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "GrappleClang"));
        }
        else
        {
            CoreGameManager.Instance.audMan.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "GrappleLaunch"));
        }
    }

    public bool BackpackFull()
    {
        for (int i = 0; i <= pm.itm.maxItem; i++)
        {
            if (items[i].itemType == Items.None)
                return false;
        }

        return true;
    }

    public void AddItem(ItemObject item)
    {
        if (pm.itm.maxItem < 0) return;

        for (int i = 0; i <= pm.itm.maxItem; i++)
        {
            if (items[i].itemType == Items.None)
            {
                items[i] = item;
                break;
            }
        }
        CoreGameManager.Instance.GetHud(pm.playerNumber).inventory.CollectItem(pm.itm.maxItem, item);
    }

    public void Remove(Items itemToRemove)
    {
        for (int i = 0; i <= pm.itm.maxItem; i++)
        {
            if (items[i].itemType == itemToRemove)
            {
                CoreGameManager.Instance.GetHud(pm.playerNumber).inventory.LoseItem(pm.itm.maxItem, items[i]);
                RemoveItem(i);
                break;
            }
        }
    }

    public void RemoveItem(int val)
    {
        CoreGameManager.Instance.GetHud(pm.playerNumber).inventory.LoseItem(pm.itm.maxItem, items[val]);
        items[val] = pm.itm.nothing;
    }

    public bool Has(Items desiredItem)
    {
        for (int i = 0; i <= pm.itm.maxItem; i++)
        {
            if (items[i].itemType == desiredItem)
                return true;
        }

        return false;
    }

    public bool HasItem()
    {
        bool[] slotLocked = (bool[])_slotLocked.GetValue(pm.itm);
        for (int i = 0; i <= pm.itm.maxItem; i++)
        {
            if (items[i] != pm.itm.nothing && !slotLocked[i])
                return true;
        }

        return false;
    }

    public void RemoveRandomItem()
    {
        bool[] slotLocked = (bool[])_slotLocked.GetValue(pm.itm);
        if (HasItem())
        {
            int num = Random.Range(0, pm.itm.maxItem + 1);
            while (items[num] == pm.itm.nothing && !slotLocked[num])
                num = Random.Range(0, pm.itm.maxItem + 1);

            RemoveItem(num);
        }
    }

    void Update()
    {
        if (pm != null)
        {
            if (pm.itm.maxItem == 0)
            {
                modifier.multiplier = 1f;
                return;
            }
            modifier.multiplier = Mathf.Max(0.2f,
                1.5f -
                Mathf.Abs((items.Count(x => x.itemType != Items.None && x.itemType != backpackEnum)
                + pm.itm.items.Count(x => x.itemType != Items.None && x.itemType != backpackEnum))
                / (float)((pm.itm.maxItem - 1f) * 2f))); // There are 16 available slots...
        }
    }

    void OnDisable()
    {
        if (pm != null && pm.GetComponent<PlayerMovementStatModifier>().modifiers.Values.ToList().Exists(x => x.Contains(modifier)))
            pm.GetComponent<PlayerMovementStatModifier>().RemoveModifier(modifier);
    }

    void OnEnable()
    {
        if (pm != null && !pm.GetComponent<PlayerMovementStatModifier>().modifiers.Values.ToList().Exists(x => x.Contains(modifier))) {
            pm.GetComponent<PlayerMovementStatModifier>().AddModifier("walkSpeed", modifier);
            pm.GetComponent<PlayerMovementStatModifier>().AddModifier("runSpeed", modifier);
        }
    }

    private void AchievementTrack(int queue)
    {
        if (queue == (int)AchievementTracker.AchievementQueue.HIDEANDSEEK_CLEAR && !AchievementTracker.Instance.HasTrigger((int)AchievementTracker.AchievementTrigger.ANTIHOARDING_FAILED))
            AchievementTracker.Instance.AwardAchievement("playablecharactersmod_backpacker_antihoarding");
    }
    private void OnDestroy() => AchievementTracker.Instance?.UnregisterAction(AchievementTrack);
}