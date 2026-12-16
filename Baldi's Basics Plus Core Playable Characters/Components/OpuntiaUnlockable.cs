using MTM101BaldAPI;
using MTM101BaldAPI.Components.Animation;
using MTM101BaldAPI.Registers;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace BBP_Playables.Core;

internal class OpuntiaRoomFunction : RoomFunction
{
    [SerializeField] internal OpuntiaObject objectPre;
    [SerializeField] internal ItemObject questItm;
    private LevelBuilder lb;
    private System.Random rng;
    public override void AfterRoomValuesCalculated(LevelBuilder builder, System.Random rng)
    {
        base.AfterRoomValuesCalculated(builder, rng);
        
        // Note to self: do not place environment objects if the level generation is not yet "finished"
        lb = builder;
        this.rng = rng;
    }

    public override void OnGenerationFinished()
    {
        base.OnGenerationFinished();
        var meta = lb.scene.GetMeta();
        if (meta?.tags.Contains("main") == true && !OpuntiaObject.Exists && rng.NextDouble() < (double)0.45f)
        {
#if !DEBUG
            var playable = PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == "The Opuntia".ToLower().Replace(" ", "") && x.info == PlayableCharsPlugin.Instance.Info).value;
            if (!(playable.unlocked || BaseGameManager.Instance is not MainGameManager || !CoreGameManager.Instance.SaveEnabled || CoreGameManager.Instance.lifeMode == LifeMode.Explorer || CoreGameManager.Instance.currentMode == Mode.Free))
#endif
            {
                var busRoom = room.ec.rooms.FirstOrDefault(rm => rm.pickups.Exists(x => x.item.itemType == Items.BusPass));
                if (busRoom != null)
                {
                    for (int i = 0; i < busRoom.pickups.Count; i++)
                        if (busRoom.pickups[i].item.itemType != Items.BusPass)
                        {
                            busRoom.pickups[i].AssignItem(questItm);
                            break;
                        }
                }
                else
                {
                    var pickups = room.ec.items.Where(x => x.item.itemType != Items.BusPass).ToList();
                    pickups[UnityEngine.Random.Range(0, pickups.Count)].AssignItem(questItm);
                }
            }
            var cell = room.ControlledRandomEventSafeCellNoGarbage(rng);
            lb.InstatiateEnvironmentObject(objectPre.gameObject, cell, Direction.North);
            cell.HardCover(objectPre.coverage.Rotated(Direction.North));
        }
    }
}

internal class OpuntiaObject : EnvironmentObject, IItemAcceptor
{
    [SerializeField] internal Items questItem;
    private bool watered;
    [SerializeField] internal CustomSpriteRendererAnimator animator;
    internal static bool Exists => FindObjectsOfType<OpuntiaObject>(false).Length > 0;
    [SerializeField] internal PropagatedAudioManager audMan;
    [SerializeField] internal SoundObject introSnd, jumpSnd, yaySnd, landSnd;
    public void InsertItem(PlayerManager player, EnvironmentController ec)
    {
        watered = true;
        animator.SetDefaultAnimation("ItemUsageIntro", 0f, true);
        animator.renderer.gameObject.SetActive(true);
        StartCoroutine(AnimationSequence());
    }
    
    private IEnumerator Popup()
    {
        Vector3 pos = animator.renderer.transform.localPosition;
        float timer = 0f;
        Vector3 Randomize(Vector3 b, float t) => new Vector3(b.x + UnityEngine.Random.Range(-1f * t, 1f * t), b.y, b.z + UnityEngine.Random.Range(-1f * t, 1f * t));
        while (timer <= 1.85f)
        {
            timer += Time.deltaTime * ec.EnvironmentTimeScale;
            animator.renderer.transform.localPosition = Randomize(pos, timer) + (Vector3.down * (4.5f - (timer / 10f)));
            animator.ChangeSpeed((timer / 1.85f) * 2f);
            yield return null;
        }
        animator.ChangeSpeed(1f);
        animator.SetDefaultAnimation("Jumping", 1f, true);
        Vector3 EaseOut(float t, Vector3 b, Vector3 c, float d)
        {
            t /= d;
            t--;
            return -c * (t * t - 1) + b;
        }
        timer = 0f;
        while (timer <= 0.25f)
        {
            timer += Time.deltaTime * ec.EnvironmentTimeScale;
            animator.renderer.transform.localPosition = EaseOut(timer, pos + (Vector3.down * 5f), pos + (Vector3.up * 1.5f), 0.25f);
            yield return null;
        }
        timer = 0f;
        while (timer <= 0.75f)
        {
            timer += Time.deltaTime * ec.EnvironmentTimeScale;
            animator.renderer.transform.localPosition = Vector3.Lerp(pos + (Vector3.up * 1.5f), pos, timer / 0.75f);
            yield return null;
        }
        audMan.PlaySingle(landSnd, 0.5f);
        animator.Play("LookAround", 1f, false);
        animator.SetDefaultAnimation("Thanking", 1f, false);
        PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Opuntia");
    }

    private IEnumerator AnimationSequence()
    {
        Vector3 pos = animator.renderer.transform.localPosition;
        audMan.QueueAudio(introSnd);
        yield return Popup();
        while (animator.AnimationId == "LookAround" || audMan.QueuedAudioIsPlaying)
            yield return null;
        audMan.PlaySingle(jumpSnd);
        audMan.PlaySingle(yaySnd);
        float timer = 0f;
        Vector3 EaseOut(float t, Vector3 b, Vector3 c, float d)
        {
            t /= d;
            t--;
            return -c * (t * t - 1) + b;
        }
        while (timer <= 1f)
        {
            timer += Time.deltaTime * ec.EnvironmentTimeScale;
            animator.renderer.transform.localPosition = EaseOut(timer, pos, pos + (Vector3.up * 1.5f), 1f);
            yield return null;
        }
        yield return new WaitForSecondsEnvironmentTimescale(ec, 1f);
        animator.renderer.gameObject.SetActive(false);
        yield break;
    }

    public bool ItemFits(Items item) => !watered && item == questItem;

    public override void LoadingFinished()
    {
        base.LoadingFinished();
        var playable = PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == "The Opuntia".ToLower().Replace(" ", "") && x.info == PlayableCharsPlugin.Instance.Info).value;
#if !DEBUG
        if (playable.unlocked || BaseGameManager.Instance is not MainGameManager || !CoreGameManager.Instance.SaveEnabled || CoreGameManager.Instance.lifeMode == LifeMode.Explorer || CoreGameManager.Instance.currentMode == Mode.Free)
        {
            gameObject.SetActive(false);
            return;
        }
#endif
        animator.SetDefaultAnimation("PreIntro", 1f, true);
        animator.renderer.gameObject.SetActive(false);
    }
}