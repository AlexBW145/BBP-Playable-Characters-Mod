using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.Registers;
using MTM101BaldAPI.Registers.Buttons;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BBP_Playables.Core;

public class TestInvention : TinkerneerObject, IItemAcceptor
{
    public override Sprite craftHUDIcon => closedSpr;
    [SerializeField] internal AudioManager audMan;
    private DijkstraMap dijkstraMap;
    private List<NavigationState_WanderFleeOverride> fleeStates = new List<NavigationState_WanderFleeOverride>();
    private EnvironmentController ec;
    [SerializeField] internal SpriteRenderer render;
    private bool playing;
    [SerializeField] internal SoundObject insertTape, playTape = Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "AntiHearing" && x.IsPrefab());
    private PlayerManager whoInvented;
    [SerializeField] internal Sprite playSpr, closedSpr;
    [SerializeField] private float time = 30f;
    public override void Create(ItemManager itm)
    {
        whoInvented = itm.pm;
        ec = itm.pm.ec;
        dijkstraMap = new DijkstraMap(ec, PathType.Const, int.MaxValue, base.transform);
        InsertItem(itm.pm, ec);
    }

    public void InsertItem(PlayerManager player, EnvironmentController ec)
    {
        playing = true;
        render.sprite = closedSpr;
        audMan.QueueAudio(playTape, true);
        audMan.SetLoop(true);
        StartCoroutine(Cooldown(time));
        dijkstraMap.QueueUpdate();
        dijkstraMap.Activate();

        if (ec.GetBaldi() != null)
            ec.GetBaldi().Distract();
    }

    public bool ItemFits(Items item)
    {
        if (item == Items.Tape && !playing)
            audMan.PlaySingle(insertTape);
        return (item == Items.Quarter || item == Items.Tape) && !playing;
    }

    private IEnumerator Cooldown(float time)
    {
        ec.MakeSilent(true);
        while (dijkstraMap.PendingUpdate)
            yield return null;

        foreach (NPC npc in ec.Npcs)
        {
            if (npc.Navigator.enabled)
            {
                NavigationState_WanderFleeOverride navigationState_WanderFleeOverride = new NavigationState_WanderFleeOverride(npc, 31, dijkstraMap);
                fleeStates.Add(navigationState_WanderFleeOverride);
                npc.navigationStateMachine.ChangeState(navigationState_WanderFleeOverride);
            }
        }

        while (time > 0f)
        {
            time -= Time.deltaTime * ec.EnvironmentTimeScale;
            yield return null;
        }

        foreach (NavigationState_WanderFleeOverride fleeState in fleeStates)
            if (fleeState != null && fleeState.npc != null)
                fleeState.End();

        dijkstraMap.Deactivate();
        fleeStates.Clear();
        audMan.FlushQueue(true);
        ec.MakeSilent(false);
        playing = false;
        render.sprite = playSpr;
    }
}

public class FakeStudentInvention : TinkerneerObject
{
    public override Sprite craftHUDIcon => GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    protected readonly int layerMask = LayerMask.GetMask("Default", "Block Raycast", "Windows");
    private bool recognizedAsFake = false;
    protected EnvironmentController ec;

    public override void Create(ItemManager itm)
    {
        ec = itm.pm.ec;
    }

    protected virtual void Update()
    {
        foreach (var baldman in ec.Npcs.Select(x => x.GetComponent<Baldi>()))
        {
            if (baldman == null) continue;
            baldman.looker.Raycast(transform, Mathf.Min((baldman.transform.position - transform.position).magnitude + baldman.Navigator.Velocity.magnitude, baldman.looker.distance, ec.MaxRaycast), layerMask, out var sighted);
            if (sighted && !recognizedAsFake)
                if (!baldman.looker.PlayerInSight())
                    baldman.Hear(null, transform.position, 114, false);
                else if (baldman.looker.PlayerInSight() || Vector3.Distance(transform.position, baldman.transform.position) < Mathf.Min(baldman.looker.distance, ec.MaxRaycast))
                {
                    recognizedAsFake = true;
                    baldman.ClearSoundLocations(false, Vector3.zero);
                }
        }
    }
    protected virtual void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("NPC") && other.gameObject.GetComponent<Baldi>() != null)
        {
            var baldman = other.gameObject.GetComponent<Baldi>();
            WeightedSelection<SoundObject>[] losesnds = baldman.loseSounds;
            baldman.AudMan.PlaySingle(WeightedSelection<SoundObject>.RandomSelection(losesnds));
            Destroy(gameObject);
            if (!recognizedAsFake && !baldman.looker.PlayerInSight())
                AchievementTracker.Instance?.AwardAchievement("playablecharactersmod_tinkereer_fooledbaldi");
        }
    }
}

public class RealStudentInvention : FakeStudentInvention
{
    [SerializeField] internal bool Apple;

    protected override void Update()
    {
        foreach (var baldman in ec.Npcs.Select(x => x.GetComponent<Baldi>()))
        {
            if (baldman == null) continue;
            baldman.looker.Raycast(transform, Mathf.Min((baldman.transform.position - transform.position).magnitude + baldman.Navigator.Velocity.magnitude, baldman.looker.distance, ec.MaxRaycast), layerMask, out var sighted);
            if (sighted && !baldman.looker.PlayerInSight())
            {
                baldman.ClearSoundLocations(false, Vector3.zero);
                baldman.Hear(null, transform.position, 127, false);
            }
        }
    }

    protected override void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("NPC") && other.GetComponent<Baldi>() != null)
        {
            var baldman = other.gameObject.GetComponent<Baldi>();
            if (Apple)
                baldman.TakeApple();
            WeightedSelection<SoundObject>[] losesnds = baldman.loseSounds;
            baldman.AudMan.PlaySingle(WeightedSelection<SoundObject>.RandomSelection(losesnds));
            Destroy(gameObject);
            if (!baldman.looker.PlayerInSight())
                AchievementTracker.Instance?.AwardAchievement("playablecharactersmod_tinkereer_fooledbaldi");
        }
    }
}

public class MathMachineRegen : TinkerneerObject
{
    public override Sprite craftHUDIcon => inactiveSpr;
    private EnvironmentController ec;
    public SpriteRenderer render;
    [SerializeField] internal AudioManager audMan;
    [SerializeField] internal SoundObject buzzSnd;
    [SerializeField] private float[] times = [
        50f,
        140f,
        230f,
        320f
    ];
    private int amountTimes;
    [SerializeField] internal Sprite activeSpr, inactiveSpr;
    private Activity targetedActivity;
    private static FieldInfo _completed = AccessTools.DeclaredField(typeof(Activity), "completed");
    private bool ActuallCompletedActivity => (bool)_completed.GetValue(targetedActivity);

    public override bool AppropriateLocation(Cell cell, PlayerManager pm) => base.AppropriateLocation(cell, pm) && cell.room.type == RoomType.Room
        && cell.room.ec.activities.Exists(x => x.room == cell.room) && cell.room.ec.activities.Find(x => x.room == cell.room) is not NoActivity;

    public override void Create(ItemManager itm)
    {
        ec = itm.pm.ec;
        RoomController room = ec.CellFromPosition(transform.position).room;
        if (ec.activities.Exists(x => x.room == room))
            targetedActivity = ec.activities.Find(x => x.room == room);

        sensorEnumeration = Sensor();
        StartCoroutine(sensorEnumeration);
    }

    private IEnumerator sensorEnumeration;
    private IEnumerator Sensor()
    {
        if (targetedActivity.room.type != RoomType.Room || targetedActivity == null || targetedActivity is NoActivity)
        {
            render.color = Color.gray;
            yield break;
        }
        while (!ActuallCompletedActivity)
            yield return null;
        yield return new WaitForSecondsEnvironmentTimescale(ec, times[amountTimes]);
        while (!ActuallCompletedActivity || targetedActivity.Resetting)
            yield return null;
        ec.GetBaldi()?.Hear(null, transform.position, 78, true);
        targetedActivity.Corrupt(false);
        targetedActivity.SetBonusMode(true);
        render.sprite = activeSpr;
        audMan.QueueAudio(buzzSnd);
        audMan.SetLoop(true);
        amountTimes++;
        if (amountTimes > times.Length - 1) amountTimes = times.Length - 1;
        while (!ActuallCompletedActivity)
            yield return null;
        render.sprite = inactiveSpr;
        audMan.FlushQueue(true);
        sensorEnumeration = Sensor();
        StartCoroutine(sensorEnumeration);
        yield break;
    }

    private void Update()
    {
        if (targetedActivity == null) return;
        if (!targetedActivity.room.Powered)
        {
            if (render.color != Color.gray)
            {
                render.color = Color.gray;
                StopCoroutine(sensorEnumeration);
            }
        }
        else if (render.color == Color.gray)
        {
            render.color = Color.white;
            StartCoroutine(sensorEnumeration);
        }
    }
}

public class HackOMatic : TinkerneerObject // Suggested by Bendabest19
{
    public override Sprite craftHUDIcon => itemobjectPre.itemSpriteLarge;
    [SerializeField] internal ItemObject itemobjectPre;
    private GameButtonBase buttonTarget;
    private Tuple<Item, ItemObject> toCleanup;
    private static readonly Dictionary<HackOMatic, GameButtonBase> AttachedMatics = new();
    private static readonly Dictionary<ItemObject, (Material, Material)> MaticsToGuide = new();
    internal static bool IsMaticButton(ItemObject itm) => MaticsToGuide.ContainsKey(itm);
    internal static (Material, Material) GetMatchingMaticButtonGuide(ItemObject itm)
    {
        MaticsToGuide.TryGetValue(itm, out var matic);
        return matic;
    }
    internal Color setColor { get; private set; } = Color.gray;
    [SerializeField] internal MeshRenderer renderer;
    internal static Material GuideMaticLarge, GuideMaticSmall;


    public override bool AppropriateLocation(Cell cell, PlayerManager pm) => base.AppropriateLocation(cell, pm) && GetRaycastedButton(pm, out _);

    private bool GetRaycastedButton(PlayerManager pm, out GameButtonBase button)
    {
        button = null;
        if (Physics.Raycast(pm.transform.position, CoreGameManager.Instance.GetCamera(pm.playerNumber).transform.forward, out var hit, pm.pc.Reach, pm.pc.ClickLayers))
        {
            var clickable = hit.transform.GetComponent<GameButtonBase>();
            if (clickable != null && clickable.transform.parent?.GetComponent<Tile>() != null && !AttachedMatics.ContainsValue(clickable))
            {
                button = clickable;
                return true;
            }
        }
        return false;
    }

    public override void Create(ItemManager itm)
    {
        int colorCount = ButtonColorManager.definedColors.Length;
        var definedColors = ButtonColorManager.definedColors.ToList();
        definedColors.Shuffle();
        bool notFound = true;
        for (int i = 0; i < colorCount; i++)
        {
            setColor = ButtonColorManager.GetColorFromKey(definedColors[UnityEngine.Random.Range(0, colorCount)]);
            bool flag = false;
            foreach (var mat in MaticsToGuide.Values)
            {
                if (mat.Item1.color == setColor)
                {
                    flag = true;
                    break;
                }
            }
            if (!flag)
            {
                notFound = false;
                break;
            }
        }
        if (notFound)
            setColor = Color.gray;
        renderer.material = Instantiate(renderer.material);
        renderer.material.SetColor(setColor);
        var itemobject = Instantiate(itemobjectPre);
        itemobject.AddMeta(itemobjectPre.GetMeta());
        ITM_HackOMatic item = Instantiate((ITM_HackOMatic)itemobject.item, MTM101BaldiDevAPI.prefabTransform, false);
        itemobject.item = item;
        GetRaycastedButton(itm.pm, out buttonTarget);
        item.buttonTarget = this;
        Material
            large = Instantiate(GuideMaticLarge),
            small = Instantiate(GuideMaticSmall);
        large.SetColor("_Color", setColor);
        small.SetColor("_Color", setColor + new Color(0f, 0f, 0f, 1f));
        MaticsToGuide.Add(itemobject, (large, small));
        var cell = itm.pm.ec.CellFromPosition(transform.position);
        if (!itm.InventoryFull())
            itm.AddItem(itemobject);
        else
            itm.pm.ec.CreateItem(cell.room, itemobject, new(cell.CenterWorldPosition.x, cell.CenterWorldPosition.z));
        toCleanup = new Tuple<Item, ItemObject>(item, itemobject);
        AttachedMatics.Add(this, buttonTarget);
        transform.localRotation = buttonTarget.transform.localRotation;
        transform.position = buttonTarget.transform.position;
    }

    internal void Press(PlayerManager pm)
    {
        if (!buttonTarget.ClickableHidden())
            buttonTarget.Clicked(pm.playerNumber);
    }

    private void OnDestroy()
    {
        if (toCleanup == null) return;
        if (CoreGameManager.Instance != null)
        {
            for (int i = 0; i < CoreGameManager.Instance.setPlayers; i++)
            {
                var itm = CoreGameManager.Instance.GetPlayer(i).itm;
                for (int j = 0; j < itm.items.Length; j++)
                {
                    if (itm.items[j] == toCleanup.Item2)
                        itm.RemoveItem(j);
                }
            }
            for (int j = 0; j < CoreGameManager.Instance.currentLockerItems.Length; j++)
            {
                if (CoreGameManager.Instance.currentLockerItems[j] == toCleanup.Item2)
                    CoreGameManager.Instance.currentLockerItems[j] = CoreGameManager.Instance.NoneItem;
            }
        }
        Destroy(renderer.material);
        AttachedMatics.Remove(this);
        ItemMetaStorage.Instance.Remove(toCleanup.Item2);
        var mats = MaticsToGuide[toCleanup.Item2];
        MaticsToGuide.Remove(toCleanup.Item2);
        Destroy(mats.Item1);
        Destroy(mats.Item2);
        Destroy(toCleanup.Item1.gameObject);
        Destroy(toCleanup.Item2);
    }
}

public class ITM_HackOMatic : Item
{
    [SerializeField] internal HackOMatic buttonTarget;
    [SerializeField] internal SoundObject pressSnd;
    public override bool Use(PlayerManager pm)
    {
        buttonTarget?.Press(pm);
        CoreGameManager.Instance.audMan.PlaySingle(pressSnd);
        Destroy(gameObject);
        return false;
    }
}