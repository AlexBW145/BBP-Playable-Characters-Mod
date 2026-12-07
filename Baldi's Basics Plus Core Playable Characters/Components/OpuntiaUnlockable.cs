using MTM101BaldAPI.Components.Animation;
using UnityEngine;
namespace BBP_Playables.Core;

internal class OpuntiaRoomFunction : RoomFunction
{
    [SerializeField] internal OpuntiaObject objectPre;
    [SerializeField] internal ItemObject questItm;
    public override void AfterRoomValuesCalculated(LevelBuilder builder, System.Random rng)
    {
        base.AfterRoomValuesCalculated(builder, rng);
        if (!OpuntiaObject.Exists)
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
    public void InsertItem(PlayerManager player, EnvironmentController ec)
    {
        watered = true;
        animator.Play("ItemUsageIntro", 1f, false);
        animator.SetDefaultAnimation("ItemUsageLoop", 1f, false);
        animator.renderer.gameObject.SetActive(true);
        //PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Opuntia");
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