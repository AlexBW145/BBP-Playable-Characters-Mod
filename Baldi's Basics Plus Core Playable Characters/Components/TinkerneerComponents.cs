using MTM101BaldAPI;
using MTM101BaldAPI.Registers;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if !DEMO
namespace BBP_Playables.Core
{
    public class TestInvention : TinkerneerObject, IItemAcceptor
    {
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
            dijkstraMap = new DijkstraMap(ec, PathType.Const, int.MaxValue, transform);
            InsertItem(itm.pm, ec);
        }

        public void InsertItem(PlayerManager player, EnvironmentController ec)
        {
            playing = true;
            render.sprite = playSpr;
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
            ec.MakeSilent(false);
            playing = false;
            render.sprite = closedSpr;
            if (whoInvented.GetPlayable().GetCurrentPlayable().name.ToLower().Replace(" ", "") != "thetinkerneer")
                Destroy(gameObject);
        }
    }

    public class FakeStudentInvention : TinkerneerObject
    {
        private readonly int layerMask = LayerMask.GetMask("Default", "Block Raycast", "Windows");
        private bool recognizedAsFake = false;
        private EnvironmentController ec;

        public override void Create(ItemManager itm)
        {
            ec = itm.pm.ec;
        }

        void Update()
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
        void OnTriggerEnter(Collider other)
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

    public class RealStudentInvention : TinkerneerObject
    {
        private bool Apple = false;
        private EnvironmentController ec;
        private readonly int layerMask = LayerMask.GetMask("Default", "Block Raycast", "Windows");

        public override void Create(ItemManager itm)
        {
            ec = itm.pm.ec;
            Apple = requiredItems.Contains(ItemMetaStorage.Instance.FindByEnum(Items.Apple).value);
        }

        void Update()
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

        void OnTriggerEnter(Collider other)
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

        public override bool AppropriateLocation(Cell cell) => base.AppropriateLocation(cell) && cell.room.category == RoomCategory.Class;

        public override void Create(ItemManager itm)
        {
            ec = itm.pm.ec;

            StartCoroutine(Sensor());
        }

        private IEnumerator Sensor()
        {
            RoomController room = ec.CellFromPosition(transform.position).room;
            if (room.category != RoomCategory.Class || !ec.activities.Exists(x => x.room == room) || !ec.activities.Find(x => x.room == room).GetType().Equals(typeof(MathMachine)))
            {
                render.color = Color.gray;
                yield break;
            }
            while (!ec.activities.Find(x => x.room == room).IsCompleted)
                yield return null;
            yield return new WaitForSecondsEnvironmentTimescale(ec, times[amountTimes]);
            ec.GetBaldi()?.Hear(null, transform.position, 78, true);
            ec.activities.Find(x => x.room == room).Corrupt(false);
            ec.activities.Find(x => x.room == room).SetBonusMode(true);
            render.sprite = activeSpr;
            audMan.QueueAudio(buzzSnd, true);
            audMan.SetLoop(true);
            amountTimes++;
            if (amountTimes > times.Length - 1) amountTimes = times.Length - 1;
            while (!ec.activities.Find(x => x.room == room).IsCompleted)
                yield return null;
            render.sprite = inactiveSpr;
            audMan.FlushQueue(true);
            StartCoroutine(Sensor());
            yield break;
        }
    }
}
#endif