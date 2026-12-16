using MTM101BaldAPI;
using MTM101BaldAPI.Components.Animation;
using MTM101BaldAPI.Registers;
using System.Collections;
using UnityEngine;
namespace BBP_Playables.Core;

internal class OpuntiaRoomFunction : RoomFunction
{
    [SerializeField] internal OpuntiaObject objectPre;
    [SerializeField] internal ItemObject questItm;
    public override void AfterRoomValuesCalculated(LevelBuilder builder, System.Random rng)
    {
        base.AfterRoomValuesCalculated(builder, rng);
        var meta = builder.scene.GetMeta();
        if (meta?.tags.Contains("main") == true && !OpuntiaObject.Exists && rng.NextDouble() < (float)0.2f)
        {
            builder.PlaceItemInRandomRoom(questItm, true, false, rng);
            var opuObject = builder.InstatiateEnvironmentObject(objectPre.gameObject, room.ControlledRandomEventSafeCellNoGarbage(rng), Direction.North);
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
    [SerializeField] internal SoundObject introSnd, jumpSnd, yaySnd;
    public void InsertItem(PlayerManager player, EnvironmentController ec)
    {
        watered = true;
        animator.Play("ItemUsageIntro", 1f, false);
        animator.SetDefaultAnimation("ItemUsageLoop", 1f, false);
        animator.renderer.gameObject.SetActive(true);
        StartCoroutine(AnimationSequence());
    }

    private IEnumerator AnimationSequence()
    {
        audMan.QueueAudio(introSnd);
        while (animator.AnimationId == "ItemUsageIntro" || audMan.QueuedAudioIsPlaying)
            yield return null;
        //PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Opuntia");
        audMan.PlaySingle(jumpSnd);
        audMan.PlaySingle(yaySnd);
        float timer = 0f;
        Vector3 pos = animator.renderer.transform.localPosition;
        Vector3 EaseOut(float t, Vector3 b, Vector3 c, float d)
        {
            t /= d;
            t--;
            return -c * (t * t - 1) + b;
        }
        while (timer <= 1f)
        {
            timer += Time.deltaTime * ec.EnvironmentTimeScale;
            animator.renderer.transform.localPosition = EaseOut(timer, pos, pos + Vector3.up * 1.5f, 1f);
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
        if (playable.unlocked || BaseGameManager.Instance is not MainGameManager || !CoreGameManager.Instance.SaveEnabled)
        {
            gameObject.SetActive(false);
            return;
        }
#endif
        animator.SetDefaultAnimation("PreIntro", 1f, true);
        animator.renderer.gameObject.SetActive(false);
    }
}