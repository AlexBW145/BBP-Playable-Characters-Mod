using HarmonyLib;
using MTM101BaldAPI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
#if !DEMO
namespace BBP_Playables.Core;

// Looker code wtf
[RequireComponent(typeof(PlayerManager), typeof(PlayerClick), typeof(PlayerEntity))]
public class ThinkerAbility : PlayableCharacterComponent
{
    private Fog ThinkerBlind = new Fog()
    {
        color = Color.black,
        startDist = 5,
        maxDist = 50,
        strength = 0.5f,
        priority = 16,
    };
    internal readonly Sticker
        smart = EnumExtensions.GetFromExtendedName<Sticker>("ThinkerSmarterSolve"),
        fast = EnumExtensions.GetFromExtendedName<Sticker>("ThinkerQuickSolve");
    private Camera cam;
    private Ray ray;
    private RaycastHit[] hits = new RaycastHit[32];
    private int hitCount;
    private readonly List<Transform> _hitTransforms = new List<Transform>();
    private bool mathMachineVisible = false;
    private float timeLooking = 0f;
    internal static AudioManager musicManPre;
    private AudioManager musicMan;
    private SoundObject cheatedSnd = Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "CashBell" && x.GetInstanceID() >= 0), blindSnd = Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "LAt_BlindStart" && x.GetInstanceID() >= 0), blindLoop = Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "LAt_BlindLoop" && x.GetInstanceID() >= 0);

    protected override void Start()
    {
        base.Start();
        musicMan = Instantiate(musicManPre, transform, false);
        cam = CoreGameManager.Instance.GetCamera(pm.playerNumber).camCom;
    }

    public override void Initialize()
    {
        base.Initialize();
        if (CoreGameManager.Instance.GetPoints(pm.playerNumber) < 50)
            CoreGameManager.Instance.AddPoints(Mathf.Abs(CoreGameManager.Instance.GetPoints(pm.playerNumber)) + Mathf.Min(50, 50 - Mathf.Abs(CoreGameManager.Instance.GetPoints(pm.playerNumber))), 0, false, false, false);
        AchievementTracker.Instance?.RegisterAction(AchievementTrack);
    }
    public override void SpoopBegin(BaseGameManager manager) => StartCoroutine(ThinkerDrain());

    private readonly static FieldInfo
        ___answerText = AccessTools.DeclaredField(typeof(MathMachine), "answerText"),
        ___answer = AccessTools.DeclaredField(typeof(MathMachine), "answer"),
        ___countTmp = AccessTools.DeclaredField(typeof(BalloonBuster), "countTmp"),
        ___solution = AccessTools.DeclaredField(typeof(BalloonBuster), "solution"),
        ___startingTotal = AccessTools.DeclaredField(typeof(BalloonBuster), "startingTotal"),
        ___hasActivity = AccessTools.DeclaredField(typeof(RoomController), "hasActivity"),
        _activityPowered = AccessTools.DeclaredField(typeof(Activity), "powered");
    private LayerMask layerMask = LayerMask.GetMask("Default", "Block Raycast", "Windows");

    private void Update()
    {
        if (pm.ec.Active && pm.plm.Entity.CurrentRoom != null)
        {
            mathMachineVisible = false;
            if (CoreGameManager.Instance.GetPoints(0) <= 0) return;
            ray.origin = transform.position;
            ray.direction = cam.transform.forward;
            hitCount = Physics.RaycastNonAlloc(ray, hits, Mathf.Min(pm.pc.reach*5, pm.ec.MaxRaycast), layerMask, QueryTriggerInteraction.Collide);
            _hitTransforms.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                _hitTransforms.Add(hits[i].transform);
                if (hits[i].collider.gameObject.GetComponentInParent<Activity>() != null)
                    mathMachineVisible = true;
            }

            if (mathMachineVisible && (bool)___hasActivity.GetValue(pm.plm.Entity.CurrentRoom))
            {
                Activity machine = _hitTransforms.FirstOrDefault(x => x.gameObject.GetComponentInParent<Activity>() != null)?.gameObject?.GetComponentInParent<Activity>();
                if (machine && (bool)_activityPowered.GetValue(machine))
                {
                    timeLooking += (1f + (0.25f * StickerManager.Instance.StickerValue(fast))) * (pm.PlayerTimeScale * Time.deltaTime);
                    if (timeLooking > 1f && _hitTransforms.Exists(x => x.gameObject.GetComponentInParent<Activity>() != null))
                    {
                        if (machine is MathMachine)
                        {
                            MathMachine mathMachine = machine as MathMachine;
                            TMP_Text answer = (TMP_Text)___answerText.GetValue(mathMachine);
                            if (answer.text == "?")
                            {
                                int correct = (int)___answer.GetValue(mathMachine);
                                answer.text = correct.ToString();
                                answer.color = Color.green;
                                // 10+ answers from Times are fucky...
                                answer.autoSizeTextContainer = false;
                                answer.autoSizeTextContainer = true;
                                mathMachine.gameObject.GetComponent<AudioManager>().PlaySingle(cheatedSnd);
                                AchievementTracker.Instance?.QueueAchievement((int)AchievementTracker.AchievementQueue.NOCHEATING_CHEATED);
                            }
                            else
                                timeLooking = 0f;
                        }
                        else if (machine is BalloonBuster)
                        {
                            BalloonBuster busterMachine = machine as BalloonBuster;
                            TMP_Text answer = (TMP_Text)___countTmp.GetValue(busterMachine);
                            int correct = (int)___solution.GetValue(busterMachine);
                            if (answer.text == "")
                            {
                                int alltotal = (int)___startingTotal.GetValue(busterMachine);
                                answer.text = (alltotal - correct).ToString();
                                answer.color = Color.green;
                                busterMachine.gameObject.GetComponent<AudioManager>().PlaySingle(cheatedSnd);
                                AchievementTracker.Instance?.QueueAchievement((int)AchievementTracker.AchievementQueue.NOCHEATING_CHEATED);
                            }
                            else
                                timeLooking = 0f;
                        }
                    }
                }
            }
            else if (timeLooking > 0f)
                timeLooking -= 1.5f * (pm.PlayerTimeScale * Time.deltaTime);
        }
    }

    private const float defaultTime = 15f;
    private IEnumerator ThinkerDrain()
    {
        bool blinded = false;
        float time = 0f;
        while (pm.ec.Active)
        {
            time = defaultTime + (5f * StickerManager.Instance.StickerValue(smart));
            while (CoreGameManager.Instance.GetPoints(pm.playerNumber) > 0)
            {
                time = defaultTime + (5f * StickerManager.Instance.StickerValue(smart));
                if (blinded)
                {
                    blinded = false;
                    pm.ec.RemoveFog(ThinkerBlind);
                    musicMan.FlushQueue(true);
                }
                while (time > 0f)
                {
                    if (CoreGameManager.Instance.GetPoints(pm.playerNumber) <= 0)
                        time = 0f;
                    time -= pm.PlayerTimeScale * Time.deltaTime;
                    yield return null;
                }
                if (!pm.ec.Active)
                    yield break;
                if (CoreGameManager.Instance.GetPoints(pm.playerNumber) > 0) CoreGameManager.Instance.AddPoints(CoreGameManager.Instance.GetPoints(pm.playerNumber) < 10 ? -CoreGameManager.Instance.GetPoints(pm.playerNumber) : -10, 0, true, CoreGameManager.Instance.GetPointsThisLevel(pm.playerNumber) >= 10, false);
                yield return null;
            }
            if (CoreGameManager.Instance.GetPoints(pm.playerNumber) <= 0 && !blinded)
            {
                blinded = true;
                pm.ec.AddFog(ThinkerBlind);
                musicMan.QueueAudio(blindSnd, true);
                musicMan.QueueAudio(blindLoop);
                musicMan.SetLoop(true);
            }
            yield return null;
        }
        yield break;
    }

    private void AchievementTrack(int queue)
    {
        if (queue == (int)AchievementTracker.AchievementQueue.MAXEDOUTPROFIT)
            AchievementTracker.Instance.AwardAchievement("playablecharactersmod_thinker_maxedoutprofit");
        else if (queue == (int)AchievementTracker.AchievementQueue.NOCHEATING_CHEATED)
            AchievementTracker.Instance.RegisterTrigger((int)AchievementTracker.AchievementTrigger.NOCHEATING_FAILED);
        else if (queue == (int)AchievementTracker.AchievementQueue.NOCHEATING_CLEARED && !AchievementTracker.Instance.HasTrigger((int)AchievementTracker.AchievementTrigger.NOCHEATING_FAILED))
            AchievementTracker.Instance.AwardAchievement("playablecharactersmod_thinker_nocheating");
    }
    private void OnDestroy() => AchievementTracker.Instance?.UnregisterAction(AchievementTrack);
}
#endif