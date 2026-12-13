using UnityEngine;

namespace BBP_Playables.Core
{
    [RequireComponent(typeof(PlayerManager), typeof(PlayerEntity))]
    public class PlrPlayableCharacterVars : MonoBehaviour
    {
        [SerializeField] private PlayableCharacter curCharacter;
        [SerializeField] private PlayerManager curPlayer;
        public static PlrPlayableCharacterVars[] PlayerPlayables { get; private set; } = new PlrPlayableCharacterVars[12];

        internal void Init(PlayerManager pm)
        {
            curPlayer = pm;
            if (PlayableCharsPlugin.Instance.gameSave.Character != null) curCharacter = PlayableCharsPlugin.Instance.gameSave.Character;
            PlayerPlayables[curPlayer.playerNumber] = this;
        }

        public PlayableCharacter GetCurrentPlayable() => curCharacter;
        public PlayerManager GetPlayer() => curPlayer;
        public static PlrPlayableCharacterVars GetPlayable(int player) => PlayerPlayables[player];
        public static PlrPlayableCharacterVars GetLocalPlayable() => CoreGameManager.Instance?.GetPlayer(0)?.GetPlayable();
    }
}
