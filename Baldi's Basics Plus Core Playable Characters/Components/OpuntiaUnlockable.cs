using UnityEngine;
namespace BBP_Playables.Components;

internal class OpuntiaRoomFunction : RoomFunction
{
    [SerializeField] internal OpuntiaObject objectPre;
    [SerializeField] internal ItemObject questItm;
    public override void AfterAllRoomsPlaced(LevelBuilder builder, System.Random rng)
    {
        base.AfterAllRoomsPlaced(builder, rng);
        builder.PlaceItemInRandomRoom(questItm, true, false, rng);
        var opuObject = builder.InstatiateEnvironmentObject(objectPre.gameObject, room.ControlledRandomEventSafeCellNoGarbage(rng), Direction.North);
    }
}

internal class OpuntiaObject : EnvironmentObject, IItemAcceptor
{
    [SerializeField] internal Items questItem;
    private bool watered;
    public void InsertItem(PlayerManager player, EnvironmentController ec)
    {
        watered = true;
    }

    public bool ItemFits(Items item) => !watered && item == questItem;

    public override void LoadingFinished()
    {
        base.LoadingFinished();
    }
}