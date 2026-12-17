using BBP_Playables.Core.Patches;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using MTM101BaldAPI.Components.Animation;
using MTM101BaldAPI.ObjectCreation;
using MTM101BaldAPI.Reflection;
using MTM101BaldAPI.Registers;
using MTM101BaldAPI.SaveSystem;
using MTM101BaldAPI.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityCipher;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BBP_Playables.Core
{
    [BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
    [BepInDependency("mtm101.rulerp.bbplus.baldidevapi", "11.0.0.0")]
    [BepInDependency("mtm101.rulerp.baldiplus.criminalpackroot", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mtm101.rulerp.baldiplus.levelstudioloader", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mtm101.rulerp.baldiplus.levelstudio", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mtm101.rulerp.baldiplus.baldiarcade", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("skid.librarylib", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInProcess("BALDI.exe")]
    [BepInProcess("Baldi's Basics Plus Prerelease.exe")]
    public class PlayableCharsPlugin : BaseUnityPlugin
    {
        private const string PLUGIN_GUID = "alexbw145.baldiplus.playablecharacters";
        private const string PLUGIN_NAME = "Custom Playable Characters in Baldi's Basics Plus (Core - Base Game)";
        private const string PLUGIN_VERSION = "0.1.6.1"; // UPDATE EVERY TIME!!

        public static PlayableCharsPlugin Instance { get; private set; }
        public static PlayableCharacterMetaStorage playablesMetaStorage { get; private set; } = new PlayableCharacterMetaStorage();
        public static TinkererScrapPartMetaStorage scrappartMetaStorage { get; private set; } = new TinkererScrapPartMetaStorage();
        internal static bool gameStarted = false;

        public static readonly AssetManager assetMan = new AssetManager();
        public static bool IsRandom => Instance?.extraSave?.Item1.componentType == typeof(PlayableRandomizer);
        internal bool unlockedCylnLoon { get; private set; } = false;
        private static SoundObject NewCharacterUnlocked => assetMan.Get<SoundObject>("Music/NewPlayerUnlocked");
        private static PlayableUnlockedUI PlayableUnlockedUI => assetMan.Get<PlayableUnlockedUI>("UnlockedCharacterUI");
        public PlayableCharacter Character => gameSave.Character;
        internal readonly PlayableCharsGame gameSave = new PlayableCharsGame();
        internal Tuple<PlayableCharacter> extraSave;

        public static ManualLogSource Log = new ManualLogSource("Playable Characters Mod Log");
        internal static readonly FieldInfo
                disableSubtitles = AccessTools.DeclaredField(typeof(AudioManager), "disableSubtitles"),
                _pitchscaleType = AccessTools.DeclaredField(typeof(PropagatedAudioManager), "pitchTimeScaleType");

        // TODO:
        /*
         * CYLN_LOON is done
         * Partygoer and her items are done
         * Troublemaker is barely done
         * Thinker is done
         * Backpacker is done
         * Tinkerneer refresh work is done but needs more inventions in the mod
         * Test Subject is done
         * Speedrunner is done
         * Opuntia is done
         */
        private void Awake()
        {
            Log = this.Logger;
            Harmony harmony = new Harmony(PLUGIN_GUID);
            Instance = this;
            harmony.PatchAllConditionals();
#if DEMO
            MTM101BaldiDevAPI.AddWarningScreen(@"<color=orange>THIS MOD IS UNFINISHED!</color>
Playable Characters Mod is a unfinished and this build is the <color=orange>full mod public demo</color> edition, things are subject to change!
There will be improvements and additions once new updates come out, but some characters currently does not have such exclusivity.", false);
#endif
            LoadingEvents.RegisterOnAssetsLoaded(Info, BBCRDataLoad(), LoadingEventOrder.Start);
            LoadingEvents.RegisterOnAssetsLoaded(Info, PreLoad(), LoadingEventOrder.Pre);
            LoadingEvents.RegisterOnAssetsLoaded(Info, ExtraLoad(), LoadingEventOrder.Post);
            ModdedSaveGame.AddSaveHandler(gameSave);
#if false
            assetMan.AddRange<string>([
                AssetLoader.MidiFromMod("mus_charSel", this, "mus_charSel.mid"),
                AssetLoader.MidiFromMod("mus_charSelINF", this, "mus_charSelINF.mid")
            ],
            [
                "charSel",
                "charSelINF"
            ]);
#endif
}

        private IEnumerator ExtraLoad()
        {
            yield return 1
                + (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.baldiarcade") ? 1 : 0) 
                + (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.levelstudioloader") ? 2 : 0) 
                + (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.levelstudio") ? 1 : 0);
            yield return "Getting compats...";
            var wrappedmeta = assetMan.Get<ItemObject>("PresentGift_Baldi").GetMeta();
            wrappedmeta.itemObjects = wrappedmeta.itemObjects.AddToArray(assetMan.Get<ItemObject>("PresentUnwrapped"));
            if (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.baldiarcade"))
                yield return ArcadeAdds.EndlessLoad();
            if (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.levelstudioloader"))
                yield return Modded.LevelEditor.LoaderAdds.LoaderLoad();
            if (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.levelstudio"))
                yield return Modded.LevelEditor.EditorAdds.EditorLoad();
        }

        private IEnumerator BBCRDataLoad()
        {
            yield return 2;
            yield return "Loading Assets...";
            AssetLoader.LocalizationFromMod(this);
            AssetLoader.LocalizationFromFunction((lang) =>
            {
                return new Dictionary<string, string>()
                {
                    { "StickerTitle_CYLNLOONLastChance", "Buggedout" },
                    { "StickerDescription_CYLNLOONLastChance", "Gives you another chance to continue the game after getting caught.\n\nNewly applied ones are not taken into account\nuntil the next level/restarted level." },
                    { "StickerTitle_CYLNLOONThrowableRespawn", "Throw--" },
                    { "StickerDescription_CYLNLOONThrowableRespawn", "Decreases the random cooldown for throwable objects." },

                    { "StickerTitle_ThinkerQuickSolve", "Faster Thinking" },
                    { "StickerDescription_ThinkerQuickSolve", "Decreases the time needed\nfor automatically thinking the answer\nfor activities by 25 miliseconds." },
                    { "StickerTitle_ThinkerSmarterSolve", "Smarter Cogs" },
                    { "StickerDescription_ThinkerSmarterSolve", "Thinker's passive YTP drain will drain slower by 5 seconds\nwhile solving a bonus question will give you extra YTPs." },

                    { "StickerTitle_TestSubjectPenalty", "Penalty Destabilizer" },
                    { "StickerDescription_TestSubjectPenalty", "As time says, this makes the incorrect answer penalty be less punishing..." },
                    { "StickerTitle_TestSubjectTimeBender", "Time Bender" },
                    { "StickerDescription_TestSubjectTimeBender", "The Test Subject has learnt how to control time and space\n\nwhere time flows depend on the\namount of people are in the same room as The Test Subject\n\nand the amount of people that are lookingat The Test Subject." },

                    { "StickerTitle_OpuntiaPhotosynthesisBoost", "Solar Storage" },
                    { "StickerDescription_OpuntiaPhotosynthesisBoost", "Opuntia's bloom now lasts longer\nat the cost of longer photosynthesis" },
                };
            });

            assetMan.AddRange<Sprite>([
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Placehold.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Default.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Fanon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "FanonTimes.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Cylnloon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Partygoer.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Thinker.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "TestSubject.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Troublemaker.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Backpacker.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Tinkerneer.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Speedrunner.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Magical.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Opuntia.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MenuSelect", "Random.png"),

                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "BackpackerBackpack_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "BackpackerBackpack_Small.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "BackpackerBackpack_SmallOpen.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "DiplomaItem_TinkererBoost.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "TinkerneerWrench_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "TinkerneerWrench_Small.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "PartygoerPresent_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "PartygoerPresent_Small.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "PartygoerWrappingBundle_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "PartygoerWrappingBundle_Small.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "MagicWand_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "MagicWand_Small.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "Inventions", "HackOMaticButtonIcon_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "Inventions", "HackOMaticButtonIcon_Small.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "QuestSpoilers", "OpuntiaQuest", "OpuntiaQuestItem_Large.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 1f, "Texture2D", "QuestSpoilers", "OpuntiaQuest", "OpuntiaQuestItem_Small.png"),

                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "Inventions", "InventionPlayerOpen.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "Inventions", "InventionPlayerClosed.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 32f, "Texture2D", "Inventions", "StudentcrowFake.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 32f, "Texture2D", "Inventions", "StudentcrowReal.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "Inventions", "BonusGen.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 50f, "Texture2D", "Inventions", "BonusGenActive.png"),

                AssetLoader.SpriteFromMod(this, Vector2.one/2f, 25f, "Texture2D", "Mgs_Magic.png"),

                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "CylnloonOneChance.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "CylnloonThrowableRespawn.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "TestSubjectPenalty.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "TestSubjectTimeBender.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "ThinkerFastThinking.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "ThinkerSmarterSolve.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "UpgradeIcons", "OpuntiaPhotosynthesisBoost.png"),

                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "AppleJunkIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "ClothingScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "EmptyDrinkIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "GlassFragsIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "JunkFoodScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "PadlockScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "PlasticScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "QuarterScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "RubberScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "SharpScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "SoundScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "TechScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "TeleporterScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "WoodScrapIcon.png"),
                AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "Texture2D", "Inventions", "ScrapParts", "ZestyJunkIcon.png"),
            ],
            [
                "Portrait/Placeholder",
                "Portrait/Default",
                "Portrait/Fanon",
                "Portrait/FanonBBT",
                "Portrait/Cylnloon",
                "Portrait/Partygoer", // By CottyKot on Gamebanana
                "Portrait/Thinker", // I should request a redesign... Redrawn by BigThinker
                "Portrait/TestSubject",
                // By https://gamebanana.com/members/3165945
                "Portrait/Troublemaker",
                "Portrait/Backpacker",
                "Portrait/Tinkerneer",
                "Portrait/Speedrunner",
                //
                "Portrait/MagicalStudent", // Character by Enkoded
                "Portrait/Opuntia", // By https://gamebanana.com/members/3165945 (again)
                "Portrait/Random",

                "Items/BackpackerBackpack_Large",
                "Items/BackpackerBackpack_Small",
                "Items/BackpackerBackpack_SmallOpen",
                "Items/EngineeringDiploma",
                "Items/TinkerneerWrench_Large",
                "Items/TinkerneerWrench_Small",
                "Items/Present_Large",
                "Items/Present_Small",
                "Items/WrappingBundle_Large",
                "Items/WrappingBundle_Small",
                "Items/MagicalStudentWand_Large",
                "Items/MagicalStudentWand_Small",
                "Items/HackOMatic_Large",
                "Items/HackOMatic_Small",
                "Items/OpuntiaQuestItem_Large",
                "Items/OpuntiaQuestItem_Small",

                "Inventions/TapeQuarterPlayerOpen",
                "Inventions/TapeQuarterPlayerClosed",
                "Inventions/StudentcrowFake",
                "Inventions/StudentcrowReal",
                "Inventions/BonusGen",
                "Inventions/BonusGenActive",

                "Items/MagicalStudentWand_Projectile",

                "Stickers/Buggedout",
                "Stickers/Throw--",
                "Stickers/Destabilizer",
                "Stickers/TimeBender",
                "Stickers/FasterThinking",
                "Stickers/SmarterCogs",
                "Stickers/SolarStorage",

                "ScrapParts/Apple",
                "ScrapParts/Clothing",
                "ScrapParts/EmptyDrink",
                "ScrapParts/GlassFrags",
                "ScrapParts/JunkFood",
                "ScrapParts/Padlock",
                "ScrapParts/Plastic",
                "ScrapParts/Quarter",
                "ScrapParts/Rubber",
                "ScrapParts/Sharp",
                "ScrapParts/Sound",
                "ScrapParts/Tech",
                "ScrapParts/TeleporterFrags",
                "ScrapParts/WoodParts",
                "ScrapParts/ZestyJunk"
            ]);
            var mgssubtitle = new Color(0f, 0.33203125f, 0.99609375f);
            assetMan.AddRange<SoundObject>([
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "mus_newplayerunlocked.mp3"), "New Player Unlocked", SoundType.Music, Color.clear),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "Tinkerneering1.wav"), "Sfx_TinkerneerConstruct", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "Tinkerneering2.wav"), "Sfx_TinkerneerConstruct", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "Tinkerneering3.wav"), "Sfx_TinkerneerConstruct", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "NPC_openingpresent1.wav"), "Sfx_ShrinkMachine_Door", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "NPC_openingpresent2.wav"), "Sfx_ShrinkMachine_Door", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "magicalplayable_prep.wav"), "Vfx_MGS_PrepMagic", SoundType.Effect, mgssubtitle),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "magicalplayable_throw.wav"), "Vfx_MGS_Magic", SoundType.Effect, mgssubtitle),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "Opuntia_spike.wav"), "Sfx_Opuntia_SpikeBurst", SoundType.Effect, Color.white, 0.25f),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "Opuntia_bloom.wav"), "Sfx_Opuntia_Bloom", SoundType.Effect, Color.white, 0.91f),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "Opuntia_bounce.wav"), "Sfx_Opuntia_Bounce", SoundType.Effect, Color.white, 0f /*0.63f*/),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "OpuntiaQuest_Appear.wav"), "Sfx_Opuntia_QuestIntro", SoundType.Effect, Color.white, 0f),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "OpuntiaQuest_Yay.wav"), "Sfx_Opuntia_QuestYay", SoundType.Voice, Color.white),

                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_JunkFood.wav"), "Sfx_Salvaging_JunkFood", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_EmptyCanister.wav"), "Sfx_Salvaging_EmptyCanister", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_Zestypiece.wav"), "Sfx_Salvaging_Zestypiece", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_ScrapParts.wav"), "Sfx_Salvaging_ScrapParts", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_SoundParts.wav"), "Sfx_Salvaging_SoundParts", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_TeleporterFrags.wav"), "Sfx_Salvaging_TeleporterFrags", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_Clothing.wav"), "Sfx_Salvaging_Clothing", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_RubberPiece.wav"), "Sfx_Salvaging_RubberPiece", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_SharpFrags.wav"), "Sfx_Salvaging_SharpFrags", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_PlasticParts.wav"), "Sfx_Salvaging_PlasticParts", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_QuarterFrags.wav"), "Sfx_Salvaging_QuarterFrags", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_Padlock.wav"), "Sfx_Salvaging_Padlock", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_UsedUpApple.wav"), "Sfx_Salvaging_UsedUpApple", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_GlassFrags.wav"), "Sfx_Salvaging_GlassFrags", SoundType.Effect, Color.white),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "ScrapSalvaging", "Salvage_WoodParts.wav"), "Sfx_Salvaging_WoodParts", SoundType.Effect, Color.white),
            ],
            [
                "Music/NewPlayerUnlocked",
                "Items/Tinkerneering1",
                "Items/Tinkerneering2",
                "Items/Tinkerneering3",
                "Items/PresentOpen1",
                "Items/PresentOpen2",
                "Items/MagicalWandPrep",
                "Items/MagicalWandUse",
                "Opuntia/SpikeBurst",
                "Opuntia/BloomEffect",
                "Opuntia/Bounce",
                "Quest/Opuntia/Intro",
                "Quest/Opuntia/Yay",

                "Salvaging/JunkFood",
                "Salvaging/EmptyCanister",
                "Salvaging/ZestyPiece",
                "Salvaging/ScrapScrap",
                "Salvaging/SoundParts",
                "Salvaging/TeleporterFrags",
                "Salvaging/Clothing",
                "Salvaging/RubberPiece",
                "Salvaging/SharpFrags",
                "Salvaging/PlasticParts",
                "Salvaging/QuarterFrags",
                "Salvaging/Padlock",
                "Salvaging/UsedUpApple",
                "Salvaging/GlassFrags",
                "Salvaging/WoodParts",
            ]);
            List<SoundObject> land = new List<SoundObject>();
            for (int i = 0; i < 5; i++)
            {
                land.Add(ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", $"Opuntia_land{i + 1}.wav"), "Sfx_Opuntia_Land", SoundType.Effect, Color.white, 0f /*0.13f*/));
                assetMan.Add($"Opuntia/Bounceland{i + 1}", land.Last());
            }
            OpuntiaController.landSnds = land.ToArray();
            assetMan.Add<SoundObject[]>("LoseLastChanceSnds", [
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "CHANCE_no.wav"), "Sfx_Lose_Buzz", SoundType.Effect, Color.green),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "CHANCE_steamexplode.wav"), "Sfx_Lose_Buzz", SoundType.Effect, Color.green),
                ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "AudioClip", "CHANCE_what.wav"), "Sfx_Lose_Buzz", SoundType.Effect, Color.green)
            ]);
            assetMan.AddRange<Texture2D>([
                AssetLoader.TextureFromMod(this, "Texture2D", "OpuntiaSpikes.png"),
                AssetLoader.TextureFromMod(this, "Texture2D", "OpuntiaSpores.png"),
                AssetLoader.TextureFromMod(this, "Texture2D", "QuestSpoilers", "OpuntiaQuest", "quest_dirtground.png"),

                AssetLoader.TextureFromMod(this, "Texture2D", "Inventions", "HackOMaticFixture.png"),
                AssetLoader.TextureFromMod(this, "Texture2D", "Inventions", "HackOMaticFixture_ColorGuide.png"),
                AssetLoader.TextureFromMod(this, "Texture2D", "Inventions", "HackOMaticButtonIcon_Large_ColorGuide.png"),
                AssetLoader.TextureFromMod(this, "Texture2D", "Inventions", "HackOMaticButtonIcon_Small_ColorGuide.png")
                ],
                [
                    "Opuntia/SpikeTex",
                    "Opuntia/SporeTex",
                    "Quest/Opuntia/DirtPavement",

                    "Inventions/HackOMaticFixture",
                    "Inventions/HackOMaticFixture/ColorGuide",
                    "Items/HackOMatic_Large/ColorGuide",
                    "Items/HackOMatic_Small/ColorGuide"
                    ]);
            assetMan.Add("Quest/Opuntia/Spritesheet", AssetLoader.SpritesFromSpritesheet(5, 1, 42f, new(0.5f, 0.835f), AssetLoader.TextureFromMod(this, "Texture2D", "QuestSpoilers", "OpuntiaQuest", "OpuntiaQuestSheet.png")));

            var itm = ItemMetaStorage.Instance;
            itm.FindByEnum(Items.Teleporter).tags.Add("playablechars_tinkererscrapparts:teleporterfrags");
            itm.FindByEnum(Items.InvisibilityElixir).tags.Add("playablechars_tinkererscrapparts:glassfrags");
            itm.FindByEnum(Items.ChalkEraser).tags.Add("playablechars_tinkererscrapparts:woodparts");
            itm.FindByEnum(Items.Scissors).tags.Add("playablechars_tinkererscrapparts:plastic");
            itm.FindByEnum(Items.PrincipalWhistle).tags.Add("playablechars_tinkererscrapparts:plastic");
            itm.FindByEnum(Items.AlarmClock).tags.Add("playablechars_tinkererscrapparts:plastic");
            /*foreach (var key in itm.FindAllWithTags(false, "shape_key"))
                key.tags.Add("playablechars_tinkererscrapparts:plastic");*/

            yield return "Trying to get BBCR Data";
            string path = Path.Combine(Directory.GetParent(Application.persistentDataPath).ToString(), "Baldi's Basics Classic Remastered", "PlayerFile_!UnassignedFile.sav");
            if (File.Exists(path))
            {
                Log.LogInfo("BBCR save file found!");
                Log.LogInfo(path);
                var bbcrdata = JsonUtility.FromJson<PlayerFileData>(RijndaelEncryption.Decrypt(File.ReadAllText(path), "!UnassignedFile"));
                if (bbcrdata.glitchWon) {
                    Log.LogInfo("NULL is defeated! Unlocking new playable character!");
                    unlockedCylnLoon = true;
                }
                else
                    Log.LogInfo("The player sucks balls.");
            }
        }
        private IEnumerator PreLoad()
        {
            yield return 5 +
                (Chainloader.PluginInfos.ContainsKey("skid.librarylib") ? 1 : 0);
            yield return "Setting up stuff";
            Resources.FindObjectsOfTypeAll<PlayerManager>().First().gameObject.AddComponent<PlrPlayableCharacterVars>();
            assetMan.Add("PlayerPrefab", Resources.FindObjectsOfTypeAll<PlayerManager>().Last());

            var unlockedUI = Instantiate(Resources.FindObjectsOfTypeAll<Gum>().ToList().First().transform.Find("GumOverlay").gameObject, MTM101BaldiDevAPI.prefabTransform).GetComponent<Canvas>();
            unlockedUI.gameObject.name = "UnlockedPlayableUI";
            unlockedUI.gameObject.SetActive(true);
            Destroy(unlockedUI.transform.Find("Image").gameObject);
            var unlockedImageParent = new GameObject("UnlockedImageParent", typeof(RectTransform)).GetComponent<RectTransform>();
            unlockedImageParent.SetParent(unlockedUI.transform);
            unlockedImageParent.anchorMin = new Vector2(1, 0);
            unlockedImageParent.anchorMax = new Vector2(1, 0);
            unlockedImageParent.pivot = new Vector2(1, 0);
            unlockedImageParent.localScale = Vector2.one / 4f;
            unlockedImageParent.sizeDelta = new Vector2(640f, 360f);
            unlockedImageParent.anchoredPosition = new Vector2(-50f, 0f);
            var unlockedTV = new GameObject("TV", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            unlockedTV.SetParent(unlockedImageParent);
            unlockedTV.gameObject.GetComponent<Image>().sprite = Resources.FindObjectsOfTypeAll<Sprite>().Last(spr => spr.name == "ScreenSwingSheet_0");
            unlockedTV.anchorMin = new Vector2(0f, 0.5f);
            unlockedTV.anchorMax = new Vector2(1f, 0.5f);
            unlockedTV.pivot = new Vector2(0.5f, 0.5f);
            unlockedTV.sizeDelta = new Vector2(0f, 360f);
            unlockedTV.localScale = new Vector3(0.6f, -1f, 1f);
            var unlockedText = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            unlockedText.rectTransform.SetParent(unlockedImageParent);
            unlockedText.text = "YOU HAVE UNLOCKED\nA NEW PLAYABLE";
            unlockedText.color = Color.white;
            unlockedText.font = BaldiFonts.ComicSans18.FontAsset();
            unlockedText.fontSize = BaldiFonts.ComicSans18.FontSize();
            unlockedText.alignment = TextAlignmentOptions.Center;
            unlockedText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            unlockedText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            unlockedText.rectTransform.pivot = new Vector2(0.5f, 1f);
            unlockedText.rectTransform.anchoredPosition = new Vector2(0f, -100f);
            unlockedText.rectTransform.localScale = Vector3.one;
            var unlockedPortrait = new GameObject("Portrait", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            unlockedPortrait.rectTransform.SetParent(unlockedImageParent, false);
            unlockedPortrait.sprite = assetMan.Get<Sprite>("Portrait/Partygoer");
            unlockedPortrait.rectTransform.anchorMin = Vector2.one / 2f;
            unlockedPortrait.rectTransform.anchorMax = Vector2.one / 2f;
            unlockedPortrait.rectTransform.pivot = Vector2.one / 2f;
            unlockedPortrait.rectTransform.localScale = Vector2.one * 1.2f;
            unlockedPortrait.rectTransform.anchoredPosition = new Vector2(0f, -35f);
            var unlockedComponent = unlockedUI.gameObject.AddComponent<PlayableUnlockedUI>();
            unlockedComponent.portraitMan = unlockedPortrait;
            unlockedComponent.textMan = unlockedText;
            unlockedComponent.animatorMan = unlockedUI.gameObject.AddComponent<CustomImageAnimator>();
            unlockedComponent.animatorMan.image = unlockedTV.GetComponent<Image>();
            unlockedComponent.animatorMan.timeScale = TimeScaleType.Null;
            Sprite[] tvsprites = Resources.FindObjectsOfTypeAll<Sprite>().ToList().FindAll(spr => spr.name.StartsWith("ScreenSwingSheet_")).ToArray();
            for (int i = 0; i < tvsprites.Length; i++)
            {
                if (tvsprites[i].name != $"ScreenSwingSheet_{i}")
                    tvsprites[i] = Resources.FindObjectsOfTypeAll<Sprite>().Last(spr => spr.name == $"ScreenSwingSheet_{i}");
            }
            unlockedComponent.animatorMan.AddAnimation("SwingIn", new SpriteAnimation(tvsprites.Reverse().ToArray(), 1f));
            unlockedComponent.animatorMan.AddAnimation("SwingOut", new SpriteAnimation(tvsprites, 1f));
            unlockedComponent.animatorMan.AddAnimation("SwingIdle", new SpriteAnimation([tvsprites.First()], 1f));
            assetMan.Add("UnlockedCharacterUI", unlockedComponent);

            var questObj = new GameObject("Opuntia Quest Object");
            questObj.ConvertToPrefab(true);
            OpuntiaObject opuntiaQuest = questObj.AddComponent<OpuntiaObject>();
            opuntiaQuest.coverage = CellCoverage.Down;
            opuntiaQuest.tileShapeMask = TileShapeMask.Open | TileShapeMask.Single | TileShapeMask.Corner;
            opuntiaQuest.animator = opuntiaQuest.gameObject.AddComponent<CustomSpriteRendererAnimator>();
            var sprites = assetMan.Get<Sprite[]>("Quest/Opuntia/Spritesheet");
            opuntiaQuest.animator.LoadAnimations(new()
            {
                { "PreIntro", new SpriteAnimation(1, [sprites[0]]) },
                { "ItemUsageIntro", new SpriteAnimation([sprites[1], sprites[2]], 0.2f) },
                { "Jumping", new SpriteAnimation(1, [sprites[4]]) },
                { "LookAround", new SpriteAnimation([sprites[0], sprites[1], sprites[0], sprites[2], sprites[0]], 2.5f) },
                { "Thanking", new SpriteAnimation(1, [sprites[3]]) }
            });
            var opuntiaQuestTrigger = opuntiaQuest.gameObject.AddComponent<CapsuleCollider>();
            opuntiaQuestTrigger.isTrigger = true;
            opuntiaQuestTrigger.height = 10f;
            opuntiaQuestTrigger.radius = 2f;
            opuntiaQuestTrigger.center = Vector3.up * 5f;
            opuntiaQuest.gameObject.layer = LayerMask.NameToLayer("Default");
            opuntiaQuest.audMan = opuntiaQuest.gameObject.AddComponent<PropagatedAudioManager>();
            opuntiaQuest.audMan.ReflectionSetVariable("usesVfx", true);
            disableSubtitles.SetValue(opuntiaQuest.audMan, true);
            opuntiaQuest.audMan.audioDevice = opuntiaQuest.gameObject.AddComponent<AudioSource>();
            opuntiaQuest.audMan.audioDevice.spatialBlend = 1f;
            opuntiaQuest.audMan.audioDevice.dopplerLevel = 0f;
            opuntiaQuest.audMan.audioDevice.playOnAwake = false;
            opuntiaQuest.audMan.audioDevice.rolloffMode = AudioRolloffMode.Linear;
            opuntiaQuest.jumpSnd = assetMan.Get<SoundObject>("Opuntia/Bounce");
            opuntiaQuest.introSnd = assetMan.Get<SoundObject>("Quest/Opuntia/Intro");
            opuntiaQuest.yaySnd = assetMan.Get<SoundObject>("Quest/Opuntia/Yay");
            opuntiaQuest.yaySnd.soundKey = "Vfx_Student_Yay";
            opuntiaQuest.landSnd = assetMan.Get<SoundObject>("Opuntia/BloomEffect");
            SpriteRenderer questSpriteRenderer = new GameObject("SpriteRenderer", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            questSpriteRenderer.transform.SetParent(opuntiaQuest.transform, false);
            opuntiaQuest.animator.renderer = questSpriteRenderer;
            questSpriteRenderer.transform.localPosition = Vector3.up * 5f;
            questSpriteRenderer.material = AssetFinder.FindOfTypeWithName<Material>("SpriteStandard_Billboard", true);
            questSpriteRenderer.gameObject.layer = LayerMask.NameToLayer("Billboard");
            var acceptable = Instantiate(AssetFinder.FindOfTypeWithName<ITM_Acceptable>("Quarter", true), MTM101BaldiDevAPI.prefabTransform, false);
            acceptable.gameObject.name = "Opuntia Quest Item";
            ItemObject questItem = new ItemBuilder(Info)
                .SetNameAndDescription("Itm_OpuntiaQuestKey", "Desc_OpuntiaQuestKey")
                .SetSprites(assetMan.Get<Sprite>("Items/OpuntiaQuestItem_Small"), assetMan.Get<Sprite>("Items/OpuntiaQuestItem_Large"))
                .SetEnum("OpuntiaQuestKey")
                .SetGeneratorCost(ItemMetaStorage.Instance.FindByEnum(Items.lostItem0).generatorCost)
                .SetItemComponent(acceptable)
                .SetShopPrice(0)
                .SetMeta(ItemFlags.None, ["quest", "clothing", "recchars:gifter_blacklist"])
                .Build();
            acceptable.ReflectionSetVariable("item", questItem.itemType);
            var playgroundPre = AssetFinder.FindOfTypeWithName<RoomFunctionContainer>("PlaygroundRoomFunction", true);
            var playgroundQuestEdition = Instantiate(playgroundPre, MTM101BaldiDevAPI.prefabTransform, false);
            playgroundQuestEdition.gameObject.name = "PlaygroundRoomFunction_OpuntiaQuest";
            var opuntiaQuestFunction = playgroundQuestEdition.gameObject.AddComponent<OpuntiaRoomFunction>();
            playgroundQuestEdition.AddFunction(opuntiaQuestFunction);
            opuntiaQuestFunction.objectPre = opuntiaQuest;
            opuntiaQuestFunction.questItm = questItem;
            opuntiaQuest.questItem = questItem.itemType;
            var pavement = Instantiate(AssetFinder.FindOfTypeWithName<GameObject>("PlaygroundPavement", true), opuntiaQuest.transform, false);
            var pavementMat = Instantiate(pavement.GetComponentInChildren<MeshRenderer>(true).material);
            pavementMat.SetMainTexture(assetMan.Get<Texture2D>("Quest/Opuntia/DirtPavement"));
            pavement.GetComponentInChildren<MeshRenderer>(true).material = pavementMat;
            pavement.GetComponentInChildren<MeshRenderer>(true).transform.localScale = new(8f, 8f, 1f);
            var rooms = Resources.FindObjectsOfTypeAll<RoomAsset>().Where(rm => rm.roomFunctionContainer == playgroundPre && rm.IsPrefab());
            var questRooms = new Dictionary<RoomAsset, RoomAsset>();
            foreach (var room in rooms)
            {
                var questRoom = Instantiate(room);
                ((UnityEngine.Object)questRoom).name = $"{((UnityEngine.Object)room).name}_OpuntiaQuest";
                questRoom.roomFunctionContainer = playgroundQuestEdition;
                questRooms.Add(room, questRoom);
            }

            yield return "Creating specific character stuff";
            CYLN_LOONComponent.prefabs.AddRange([
                Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "Table_Test"),
                Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "Chair_Test"),
                //Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "Decor_Banana")
                ]);
            var thorwable = new EntityBuilder()
                .AddTrigger(4f)
                .SetBaseRadius(0.5f)
                .SetName("CYLN_Throwable")
                .SetLayer("ClickableEntities")
                .AddRenderbaseFunction((entity) =>
                {
                    var renderbase = new GameObject("RenderBase", typeof(MeshFilter), typeof(MeshRenderer));
                    renderbase.transform.SetParent(entity.transform, false);
                    renderbase.layer = LayerMask.NameToLayer("Ignore Raycast B");
                    renderbase.AddComponent<MeshFilter>();
                    renderbase.AddComponent<MeshRenderer>();
                    entity.gameObject.AddComponent<RendererContainer>().renderers = [renderbase.GetComponent<MeshRenderer>()];
                    return renderbase.transform;
                })
                .Build();
            thorwable.gameObject.AddComponent<ThrowableObject>().entity = thorwable;
            assetMan.Add("CYLN_Throwable", thorwable);

            NPC_Present.sounds = [assetMan.Get<SoundObject>("Items/PresentOpen1"), assetMan.Get<SoundObject>("Items/PresentOpen2")];
            assetMan.Add<ItemObject>("PresentUnwrapped", new ItemBuilder(Info)
                    .SetItemComponent<ITM_PartygoerPresent>()
                    .SetEnum("PartygoerPresentUnwrapped")
                    .SetNameAndDescription("Itm_PartygoerPresentUnwrapped", "Desc_PartygoerPresentUnwrapped")
                    .SetShopPrice(25)
                    .SetGeneratorCost(5)
                    .SetSprites(assetMan.Get<Sprite>("Items/WrappingBundle_Small"), assetMan.Get<Sprite>("Items/WrappingBundle_Large"))
                    .SetMeta(ItemFlags.Unobtainable, ["gift", "StackableItems_NotAllowStacking"])
                    .Build());
            var present = assetMan.Get<ItemObject>("PresentUnwrapped").item as ITM_PartygoerPresent;
            present.Unwrapped = true;
            var presentmeta = new ItemMetaData(Info, []);
            presentmeta.flags = ItemFlags.Unobtainable;
            presentmeta.tags.Add("gift"); // Lacks `AddRange` (Why you Microsoft!!)
            presentmeta.tags.Add("StackableItems_NotAllowStacking");
            presentmeta.tags.Add("recchars:gifter_blacklist");
            for (int npc = 1; npc <= 13; npc++)
            {
                var goodpresent = new ItemBuilder(Info)
                    .SetItemComponent<ITM_PartygoerPresent>()
                    .SetEnum("PartygoerPresent")
                    .SetNameAndDescription("Itm_PartygoerPresent", "Desc_PartygoerPresent")
                    .SetShopPrice(25)
                    .SetGeneratorCost(5)
                    .SetSprites(assetMan.Get<Sprite>("Items/Present_Small"), assetMan.Get<Sprite>("Items/Present_Large"))
                    .SetMeta(presentmeta)
                    .Build();
                goodpresent.item.GetComponent<ITM_PartygoerPresent>().Gift = (Character)npc;
                assetMan.Add<ItemObject>("PresentGift_" + ((Character)npc).ToStringExtended(), goodpresent);
            }

            #region PRESENTS
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.Baldi, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "BAL_Apple"));
            NPC_PresentAftermath.actions.Add(global::Character.Baldi, (npc) =>
            {
                Baldi bald = npc as Baldi;
                int chance = UnityEngine.Random.Range(1, 8);
                if (chance >= 7) // Sudden Bomb
                {
                    var animator = bald.gameObject.GetOrAddComponent<CustomSpriteRendererAnimator>();
                    animator.renderer = bald.spriteRenderer[0];
                    animator.AddAnimation("burn", new SpriteAnimation([Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiPicnic_Sheet_39"), Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiPicnic_Sheet_40"), Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiPicnic_Sheet_41")], 0.2f));
                    bald.AudMan.QueueAudio(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "Fuse"), true);
                    bald.AudMan.SetLoop(true);
                    IEnumerator BombMan()
                    {
                        float time = 1.2f;
                        bald.spriteRenderer[0].sprite = Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiApple_0");
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bald.TimeScale;
                            yield return null;
                        }
                        bald.AudMan.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "BAL_NoPasss"));
                        time = 0.5f;
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bald.TimeScale;
                            yield return null;
                        }
                        bald.AudMan.FlushQueue(true);
                        bald.BreakRuler();
                        bald.AudMan.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "Explosion"));
                        bald.AudMan.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "BAL_Ohh"));
                        animator.SetDefaultAnimation("burn", 1f);
                        bald.spriteRenderer[0].transform.localScale = new Vector3(0.05f, 0.1f, 0.05f);
                        time = 6.2f; // Don't ask...
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bald.TimeScale;
                            yield return null;
                        }
                        Destroy(animator);
                        time = 19f;
                        bald.spriteRenderer[0].transform.localScale = Vector3.one;
                        bald.GetAngry(1f);
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bald.TimeScale;
                            yield return null;
                        }
                        bald.RestoreRuler();
                        yield break;
                    }
                    bald.StartCoroutine(BombMan());
                    return 7.9f;
                }
                else if (chance >= 3 && chance <= 6) // New Ruler
                {

                }
                else // An Apple
                {
                    bald.GetComponent<Animator>().enabled = true;
                    IEnumerator WaitForApple(Baldi itsbald)
                    {
                        while (itsbald.behaviorStateMachine.CurrentState is NPC_PresentAftermath)
                            yield return null;
                        itsbald.TakeApple();
                        yield break;
                    }
                    bald.StartCoroutine(WaitForApple(bald));
                    return 0f;
                }
                return 1f;
            });
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.Principal, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "PRI_Scold3"));
            NPC_PresentAftermath.actions.Add(global::Character.Principal, (npc) =>
            {
                Principal pri = npc as Principal;
                PlayerManager player = pri.ReflectionGetVariable("targetedPlayer") as PlayerManager;
                int chance = UnityEngine.Random.Range(-1, 8);
                if (chance >= 3 && player != null && player.plm.Entity.CurrentRoom?.functionObject?.GetComponent<DetentionRoomFunction>() != null) // Free Detention Pass
                {
                    if ((bool)player.plm.Entity.CurrentRoom.functionObject.GetComponent<DetentionRoomFunction>().ReflectionGetVariable("active"))
                    {
                        player.plm.Entity.CurrentRoom.functionObject.GetComponent<DetentionRoomFunction>().Activate(0f, pri.ec);
                        foreach (Door door in player.plm.Entity.CurrentRoom.doors)
                            door.Unlock();
                        return 0f;
                    }
                }
                else if (chance <= 1)
                {
                    float nearest = float.PositiveInfinity;
                    foreach (var plr in pri.ec.Players.Where(player => player != null))
                        if (Vector3.Distance(pri.transform.position, plr.transform.position) < nearest)
                            player = plr;
                    if (player != null)
                    {
                        player.RuleBreak(chance == 1 ? "Lockers" : "Faculty", 99, -5f);
                        pri.ObservePlayer(player);
                    }
                    return 0f;
                }
                return 1f;
            });
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.Bully, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "BUL_TakeThat"));
            NPC_PresentAftermath.actions.Add(global::Character.Bully, (npc) =>
            {
                Bully bul = npc as Bully;
                if (UnityEngine.Random.Range(1, 8) >= 6) // Sudden Bomb
                {
                    var Audman = bul.GetComponent<AudioManager>();
                    var animator = npc.gameObject.GetOrAddComponent<CustomSpriteRendererAnimator>();
                    animator.renderer = npc.spriteRenderer[0];
                    animator.AddAnimation("burn", new SpriteAnimation([Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiPicnic_Sheet_39"), Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiPicnic_Sheet_40"), Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "BaldiPicnic_Sheet_41")], 0.2f));
                    Audman.QueueAudio(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "Fuse"), true);
                    Audman.SetLoop(true);
                    IEnumerator BombMan()
                    {
                        float time = 1.2f;
                        //bul.spriteRenderer[0].sprite = Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "bully_final");
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bul.TimeScale;
                            yield return null;
                        }
                        Audman.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "BUL_NoItems"));
                        time = 0.4f;
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bul.TimeScale;
                            yield return null;
                        }
                        Audman.FlushQueue(true);
                        Audman.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "Explosion"));
                        animator.SetDefaultAnimation("burn", 1f);
                        bul.spriteRenderer[0].transform.localScale = new Vector3(0.05f, 0.1f, 0.05f);
                        time = 6.3f; // Don't ask...
                        while (time > 0)
                        {
                            time -= Time.deltaTime * bul.TimeScale;
                            yield return null;
                        }
                        Destroy(animator);
                        time = 19f;
                        bul.spriteRenderer[0].transform.localScale = Vector3.one;
                        bul.spriteRenderer[0].sprite = Resources.FindObjectsOfTypeAll<Sprite>().Last(x => x.name == "bully_final");
                        bul.Hide();
                        yield break;
                    }
                    bul.StartCoroutine(BombMan());
                    return 7.9f;
                }
                else // Generious
                {
                    bul.Hide();
                    bul.GetComponent<AudioManager>().PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "BUL_Donation"));
                    return 0f;
                }
            });
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.Beans, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "Ben_HippityHey"));
            NPC_PresentAftermath.actions.Add(global::Character.Beans, (npc) =>
            {
                Beans ben = npc as Beans;
                return 2f; // How tf Beans has no randomness applied??
            });
            /*NPC_PresentAftermath.actions.Add(global::Character.Crafters, (npc) =>
            {
                ArtsAndCrafters crafters = npc as ArtsAndCrafters;
                return 0f; // Same for Crafters...
            });*/
            NPC_PresentAftermath.actions.Add(global::Character.Sweep, (npc) =>
            {
                return 1f; // Can't do anything with him...
            });
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.Pomp, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "NoL_JustinTime"));
            NPC_PresentAftermath.actions.Add(global::Character.Pomp, (npc) =>
            {
                NoLateTeacher pomp = npc as NoLateTeacher;
                var curstate = pomp.behaviorStateMachine.currentState as NPC_PresentAftermath;
                if (curstate.PreviousState is NoLateTeacher_Waiting)
                    pomp.Dismiss();
                pomp.behaviorStateMachine.ChangeState(new NoLateTeacher_Cooldown(pomp, pomp.Cooldown));
                pomp.behaviorStateMachine.ChangeNavigationState(new NavigationState_WanderRounds(pomp, 0));
                return 0f;
            });
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.Playtime, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "PT_Laugh"));
            NPC_PresentAftermath.actions.Add(global::Character.Playtime, (npc) =>
            {
                Playtime pt = npc as Playtime;
                if (UnityEngine.Random.Range(1, 6) <= 2) // HOW DARE YOU NOT GIVE HER A NEW JUMPROPE??
                    return 2f;
                pt.GetComponent<AudioManager>().PlaySingle(pt.ReflectionGetVariable("audCongrats") as SoundObject);
                pt.behaviorStateMachine.ChangeState(new Playtime_Cooldown(pt, pt, 25f));
                return 0f;
            });
            ITM_PartygoerPresent.RewardedSound.Add(global::Character.DrReflex, Resources.FindObjectsOfTypeAll<SoundObject>().Last(snd => snd.name == "DrR_GoodJob"));
            NPC_PresentAftermath.actions.Add(global::Character.DrReflex, (npc) =>
            {
                DrReflex reflex = npc as DrReflex;
                var curstate = reflex.behaviorStateMachine.currentState as NPC_PresentAftermath;
                reflex.AudioManager.FlushQueue(true);
                if ((curstate.PreviousState is DrReflex_Testing && !reflex.PlayerLeft(reflex.ec.Players[0])) || curstate.PreviousState is not DrReflex_Testing)
                    reflex.behaviorStateMachine.ChangeState(new DrReflex_Wandering(reflex, 30f));
                if (!reflex.PlayerLeft(reflex.ec.Players[0]))
                    reflex.ReflectionInvoke("WinTest", []);
                else if (curstate.PreviousState is DrReflex_Testing)
                {
                    /*reflex.behaviorStateMachine.ChangeState(new NpcState(reflex));
                    reflex.behaviorStateMachine.ChangeNavigationState(new NavigationState_DoNothing(reflex, 127));
                    reflex.EndTest(false, reflex.players[0]);*/
                    return 0f;
                }
                return 4f;
            });
            #endregion

            assetMan.Add<ItemObject>("BackpackClosed", new ItemBuilder(Info)
                    .SetItemComponent<ITM_BackpackerBackpack>()
                    .SetEnum("BackpackerBackpack")
                    .SetNameAndDescription("Itm_BackpackerBackpack", "Desc_BackpackerBackpack")
                    .SetShopPrice(int.MaxValue)
                    .SetGeneratorCost(int.MaxValue)
                    .SetAsNotOverridable()
                    .SetSprites(assetMan.Get<Sprite>("Items/BackpackerBackpack_Small"), assetMan.Get<Sprite>("Items/BackpackerBackpack_Large"))
                    .SetMeta(ItemFlags.MultipleUse | ItemFlags.Unobtainable, ["CharacterItemImportant", "recchars:gifter_blacklist"])
                    .Build());
            var backpackMeta = assetMan.Get<ItemObject>("BackpackClosed").GetMeta();
            assetMan.Add<ItemObject>("BackpackOpen", new ItemBuilder(Info)
                    .SetItemComponent<ITM_BackpackerBackpack>()
                    .SetEnum("BackpackerBackpack")
                    .SetNameAndDescription("Itm_BackpackerBackpack", "Desc_BackpackerBackpack")
                    .SetShopPrice(int.MaxValue)
                    .SetGeneratorCost(int.MaxValue)
                    .SetAsNotOverridable()
                    .SetSprites(assetMan.Get<Sprite>("Items/BackpackerBackpack_SmallOpen"), assetMan.Get<Sprite>("Items/BackpackerBackpack_Large"))
                    .SetMeta(backpackMeta)
                    .Build());
            assetMan.Add<ItemObject>("TinkerneerWrench", new ItemBuilder(Info)
                    .SetItemComponent<ITM_TinkerneerWrench>()
                    .SetEnum("TinkerneerWrench")
                    .SetNameAndDescription("Itm_TinkerneerWrench", "Desc_TinkerneerWrench")
                    .SetShopPrice(3000)
                    .SetGeneratorCost(75)
                    .SetSprites(assetMan.Get<Sprite>("Items/TinkerneerWrench_Small"), assetMan.Get<Sprite>("Items/TinkerneerWrench_Large"))
                    .SetMeta(ItemFlags.MultipleUse | ItemFlags.Persists, ["CharacterItemImportant"])
                    .Build());
            var wrench = assetMan.Get<ItemObject>("TinkerneerWrench").item as ITM_TinkerneerWrench;
            wrench.hudPre = Instantiate(Resources.FindObjectsOfTypeAll<Gum>().Last(x => x.IsPrefab()).transform.Find("GumOverlay").gameObject, wrench.transform).GetComponent<Canvas>();
            wrench.hudPre.name = "TinkerInventHUD";
            var hudImage = wrench.hudPre.GetComponentInChildren<Image>(true);
            hudImage.sprite = null;
            hudImage.color = new Color(0f, 0f, 0f, 0.5f);
            hudImage.rectTransform.anchorMin = Vector2.zero;
            hudImage.rectTransform.anchorMax = Vector2.one;
            hudImage.rectTransform.pivot = Vector2.one / 2f;
            hudImage.rectTransform.anchoredPosition3D = Vector3.zero;
            wrench.errorMaybe = AssetFinder.FindOfTypeWithName<SoundObject>("ErrorMaybe", true);
#if false
            TextMeshProUGUI text = Instantiate(Resources.FindObjectsOfTypeAll<Jumprope>().Last(s => s.name == "Jumprope" && s.IsPrefab()).GetComponentInChildren<TextMeshProUGUI>(), wrench.hudPre.transform, worldPositionStays: true);
            text.color = Color.white;
            text.enableAutoSizing = true;
            text.alignment = TextAlignmentOptions.Center;
            text.gameObject.SetActive(true);
            text.transform.localScale = Vector3.one;
#else
            #region UISETUP
            var uiMat = AssetFinder.FindOfTypeWithName<Material>("UI_AsSprite", true);
            var craftHUD = wrench.hudPre.gameObject.AddComponent<TinkererCraftHUD>(); // I see you readers, I blueprinted on Unity Editor and then recreate the creation on code.
            int uiLayer = LayerMask.NameToLayer("UI");
            var baseImage = new GameObject("Base", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            baseImage.SetParent(craftHUD.transform, false);
            baseImage.GetComponent<Image>().color = new Color(0.7f, 0.7f, 0.7f, 1f);
            baseImage.anchorMin = Vector2.zero;
            baseImage.anchorMax = Vector2.one;
            baseImage.pivot = Vector2.one / 2f;
            baseImage.anchoredPosition3D = Vector3.zero;
            baseImage.sizeDelta = Vector2.one * -60f;
            baseImage.gameObject.layer = uiLayer;
            baseImage.localScale = Vector3.one;
            var scroll = new GameObject("InventionCraftListScroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect)).GetComponent<ScrollRect>();
            scroll.GetComponent<RectTransform>().SetParent(baseImage, false);
            scroll.GetComponent<RectTransform>().anchorMin = new(0f, 1f);
            scroll.GetComponent<RectTransform>().anchorMax = new(1f, 1f);
            scroll.GetComponent<RectTransform>().pivot = new(0.5f, 1f);
            scroll.GetComponent<RectTransform>().sizeDelta = new(-20f, 50f);
            scroll.GetComponent<RectTransform>().anchoredPosition = Vector2.up * -30f;
            scroll.transform.localScale = Vector3.one;
            scroll.gameObject.layer = uiLayer;
            scroll.GetComponent<Image>().color = new(0.3f, 0.3f, 0.3f, 1f);
            scroll.viewport = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            scroll.viewport.SetParent(scroll.transform, false);
            scroll.viewport.gameObject.layer = uiLayer;
            scroll.viewport.anchorMin = Vector2.zero;
            scroll.viewport.anchorMax = Vector2.one;
            scroll.viewport.pivot = Vector2.one / 2f;
            scroll.viewport.anchoredPosition3D = Vector3.zero;
            scroll.viewport.sizeDelta = Vector2.zero;
            scroll.viewport.transform.localScale = Vector3.one;
            scroll.viewport.GetComponent<Mask>().showMaskGraphic = false;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            var content = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(scroll.viewport, false);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.pivot = Vector2.one / 2f;
            content.anchoredPosition3D = Vector3.zero;
            content.sizeDelta = Vector2.zero;
            content.gameObject.layer = uiLayer;
            content.transform.localScale = Vector3.one;
            scroll.content = content;
            var horzLayoutGroup = content.GetComponent<HorizontalLayoutGroup>();
            horzLayoutGroup.spacing = 2f;
            horzLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
            horzLayoutGroup.childForceExpandHeight = false; horzLayoutGroup.childForceExpandWidth = false;
            horzLayoutGroup.childControlHeight = false; horzLayoutGroup.childControlWidth = false;
            horzLayoutGroup.childScaleWidth = true;
            craftHUD.inventionPre = new GameObject("InventionPre", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            craftHUD.inventionPre.gameObject.layer = uiLayer;
            craftHUD.inventionPre.SetParent(content, false);
            craftHUD.inventionPre.anchoredPosition3D = Vector3.zero;
            craftHUD.inventionPre.sizeDelta = Vector3.one * 50f;
            craftHUD.inventionPre.transform.localScale = Vector3.one;
            Scrollbar scrollbar = new GameObject("HorizontalScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar)).GetComponent<Scrollbar>();
            scrollbar.transform.SetParent(scroll.transform, false);
            scrollbar.gameObject.layer = uiLayer;
            scrollbar.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            scrollbar.GetComponent<RectTransform>().anchorMax = new(1f, 0f);
            scrollbar.GetComponent<RectTransform>().pivot = Vector2.zero;
            scrollbar.GetComponent<RectTransform>().sizeDelta = new(0f, 5f);
            scrollbar.GetComponent<RectTransform>().anchoredPosition3D = Vector3.zero;
            scrollbar.transform.localScale = Vector3.one;
            scrollbar.transition = Selectable.Transition.None;
            scrollbar.navigation = Navigation.defaultNavigation;
            scrollbar.direction = Scrollbar.Direction.LeftToRight;
            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
            slidingArea.SetParent(scrollbar.transform, false);
            slidingArea.gameObject.layer = uiLayer;
            slidingArea.anchorMin = Vector2.zero;
            slidingArea.anchorMax = Vector2.one;
            slidingArea.pivot = Vector2.one / 2f;
            slidingArea.sizeDelta = Vector2.zero;
            slidingArea.anchoredPosition3D = Vector3.zero;
            slidingArea.transform.localScale = Vector3.one;
            scrollbar.handleRect = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            scrollbar.handleRect.SetParent(slidingArea, false);
            scrollbar.handleRect.gameObject.layer = uiLayer;
            scrollbar.handleRect.anchorMin = Vector2.zero;
            scrollbar.handleRect.anchorMax = Vector2.one;
            scrollbar.handleRect.pivot = Vector2.one / 2f;
            scrollbar.handleRect.sizeDelta = Vector2.zero;
            scrollbar.handleRect.anchoredPosition3D = Vector3.zero;
            scrollbar.handleRect.localScale = Vector3.one;
            scroll.horizontalScrollbar = scrollbar;
            scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            craftHUD.inventionsScrollRect = scroll;

            var scrapinventory = new GameObject("Inventory", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            scrapinventory.transform.SetParent(baseImage, false);
            scrapinventory.gameObject.layer = uiLayer;
            scrapinventory.color = new(0.3f, 0.3f, 0.3f, 1f);
            scrapinventory.rectTransform.anchorMin = scrapinventory.rectTransform.anchorMax = scrapinventory.rectTransform.pivot = new(1f, 0f);
            scrapinventory.rectTransform.sizeDelta = new(200f, 185f);
            scrapinventory.rectTransform.anchoredPosition = new(-30f, 30f);
            scrapinventory.rectTransform.localScale = Vector3.one;
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(scrapinventory.rectTransform, false);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.pivot = Vector2.one / 2f;
            content.anchoredPosition3D = Vector3.zero;
            content.sizeDelta = Vector2.zero;
            content.gameObject.layer = uiLayer;
            content.transform.localScale = Vector3.one;
            var gridlayoutGroup = content.gameObject.AddComponent<GridLayoutGroup>();
            gridlayoutGroup.cellSize = new(20f, 27.5f);
            gridlayoutGroup.spacing = Vector2.zero;
            gridlayoutGroup.startCorner = GridLayoutGroup.Corner.UpperLeft;
            gridlayoutGroup.startAxis = GridLayoutGroup.Axis.Horizontal;
            gridlayoutGroup.childAlignment = TextAnchor.UpperLeft;
            gridlayoutGroup.constraint = GridLayoutGroup.Constraint.Flexible;
            craftHUD.scrapInventoryPre = new GameObject("ScrapPre", typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            craftHUD.scrapInventoryPre.SetParent(content, false);
            craftHUD.scrapInventoryPre.gameObject.layer = uiLayer;
            craftHUD.scrapInventoryPre.pivot = Vector2.one / 2f;
            craftHUD.scrapInventoryPre.localScale = Vector3.one;
            Image icon = new GameObject("Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            icon.rectTransform.SetParent(craftHUD.scrapInventoryPre, false);
            icon.gameObject.layer = uiLayer;
            icon.rectTransform.localScale = Vector3.one;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new(0.5f, 1f);
            icon.rectTransform.sizeDelta = Vector2.one * 15f;
            icon.rectTransform.anchoredPosition3D = Vector3.zero;
            TextMeshProUGUI textui = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            textui.rectTransform.SetParent(craftHUD.scrapInventoryPre, false);
            textui.gameObject.layer = uiLayer;
            textui.rectTransform.localScale = Vector3.one;
            textui.rectTransform.anchorMin = textui.rectTransform.anchorMax = textui.rectTransform.pivot = new(0.5f, 0f);
            textui.rectTransform.sizeDelta = new(20f, 12.5f);
            textui.rectTransform.anchoredPosition3D = Vector3.zero;
            textui.font = BaldiFonts.ComicSans12.FontAsset();
            textui.fontSize = 12f;
            textui.text = "0X";
            textui.alignment = TextAlignmentOptions.Bottom;
            craftHUD.inventoryContent = content;
            var tooltipButRect = new GameObject("TooltipHover", typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            tooltipButRect.SetParent(craftHUD.scrapInventoryPre, false);
            tooltipButRect.anchorMin = Vector2.zero;
            tooltipButRect.anchorMax = Vector2.one;
            tooltipButRect.pivot = Vector2.one / 2f;
            tooltipButRect.anchoredPosition3D = Vector3.zero;
            tooltipButRect.sizeDelta = Vector2.zero;
            tooltipButRect.gameObject.layer = uiLayer;
            tooltipButRect.transform.localScale = Vector3.one;
            tooltipButRect.gameObject.tag = "Button";
            StandardMenuButton tooltipBut = tooltipButRect.gameObject.AddComponent<StandardMenuButton>();
            tooltipBut.eventOnHigh = true;
            tooltipBut.gameObject.AddComponent<Image>().color = Color.yellow - new Color(0f, 0f, 0f, 1f);

            var scrapCosts = new GameObject("RequiredScraps", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            scrapCosts.transform.SetParent(baseImage, false);
            scrapCosts.gameObject.layer = uiLayer;
            scrapCosts.color = new(0.3f, 0.3f, 0.3f, 1f);
            scrapCosts.rectTransform.anchorMin = scrapCosts.rectTransform.anchorMax = scrapCosts.rectTransform.pivot = new(1f, 0f);
            scrapCosts.rectTransform.sizeDelta = new(30f, 210f);
            scrapCosts.rectTransform.anchoredPosition = new(-235f, 5f);
            scrapCosts.rectTransform.localScale = Vector3.one;
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(scrapCosts.rectTransform, false);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.pivot = Vector2.one / 2f;
            content.anchoredPosition3D = Vector3.zero;
            content.sizeDelta = Vector2.zero;
            content.gameObject.layer = uiLayer;
            content.transform.localScale = Vector3.one;
            gridlayoutGroup = content.gameObject.AddComponent<GridLayoutGroup>();
            gridlayoutGroup.cellSize = new(20f, 27.5f);
            gridlayoutGroup.spacing = Vector2.zero;
            gridlayoutGroup.startCorner = GridLayoutGroup.Corner.UpperLeft;
            gridlayoutGroup.startAxis = GridLayoutGroup.Axis.Vertical;
            gridlayoutGroup.childAlignment = TextAnchor.UpperCenter;
            gridlayoutGroup.constraint = GridLayoutGroup.Constraint.Flexible;
            craftHUD.scrapCostPre = new GameObject("ScrapCostPre", typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            craftHUD.scrapCostPre.SetParent(content, false);
            craftHUD.scrapCostPre.gameObject.layer = uiLayer;
            craftHUD.scrapCostPre.pivot = Vector2.one / 2f;
            craftHUD.scrapCostPre.localScale = Vector3.one;
            icon = new GameObject("Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            icon.rectTransform.SetParent(craftHUD.scrapCostPre, false);
            icon.gameObject.layer = uiLayer;
            icon.rectTransform.localScale = Vector3.one;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new(0.5f, 1f);
            icon.rectTransform.sizeDelta = Vector2.one * 15f;
            icon.rectTransform.anchoredPosition3D = Vector3.zero;
            textui = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            textui.rectTransform.SetParent(craftHUD.scrapCostPre, false);
            textui.gameObject.layer = uiLayer;
            textui.rectTransform.localScale = Vector3.one;
            textui.rectTransform.anchorMin = textui.rectTransform.anchorMax = textui.rectTransform.pivot = new(0.5f, 0f);
            textui.rectTransform.sizeDelta = new(30f, 12.5f);
            textui.rectTransform.anchoredPosition3D = Vector3.zero;
            textui.font = BaldiFonts.ComicSans12.FontAsset();
            textui.fontSize = 12f;
            textui.text = "0/30";
            textui.alignment = TextAlignmentOptions.Bottom;
            craftHUD.scrapCostContent = content;
            tooltipButRect = new GameObject("TooltipHover", typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            tooltipButRect.SetParent(craftHUD.scrapCostPre, false);
            tooltipButRect.anchorMin = Vector2.zero;
            tooltipButRect.anchorMax = Vector2.one;
            tooltipButRect.pivot = Vector2.one / 2f;
            tooltipButRect.anchoredPosition3D = Vector3.zero;
            tooltipButRect.sizeDelta = Vector2.zero;
            tooltipButRect.gameObject.layer = uiLayer;
            tooltipButRect.transform.localScale = Vector3.one;
            tooltipButRect.gameObject.tag = "Button";
            tooltipBut = tooltipButRect.gameObject.AddComponent<StandardMenuButton>();
            tooltipBut.eventOnHigh = true;
            tooltipBut.gameObject.AddComponent<Image>().color = Color.yellow - new Color(0f, 0f, 0f, 1f);

            craftHUD.inventionPre.gameObject.SetActive(false);
            craftHUD.scrapCostPre.gameObject.SetActive(false);
            craftHUD.scrapInventoryPre.gameObject.SetActive(false);

            craftHUD.tooltipMan = craftHUD.gameObject.AddComponent<TooltipController>();
            craftHUD.tooltipMan.ReflectionSetVariable("xMax", 470f);
            craftHUD.tooltipMan.ReflectionSetVariable("xMin", 10f);
            craftHUD.tooltipMan.ReflectionSetVariable("xBuffer", 6);
            craftHUD.tooltipMan.ReflectionSetVariable("yBuffer", 8);
            var tooltipBase = new GameObject("TooltipBase", typeof(RectTransform)).GetComponent<RectTransform>();
            tooltipBase.SetParent(craftHUD.transform, false);
            tooltipBase.gameObject.layer = uiLayer;
            tooltipBase.localScale = Vector3.one;
            tooltipBase.anchorMin = tooltipBase.anchorMax = tooltipBase.pivot = Vector2.one / 2f;
            tooltipBase.sizeDelta = Vector2.one * 100f;
            tooltipBase.localPosition = new(-240f, 180f);

            var tooltip = new GameObject("Tooltip", typeof(RectTransform)).GetComponent<RectTransform>();
            tooltip.SetParent(tooltipBase, false);
            tooltip.gameObject.layer = uiLayer;
            tooltip.localScale = Vector3.one;
            tooltip.anchorMin = tooltip.anchorMax = tooltip.pivot = Vector2.one / 2f;
            tooltip.sizeDelta = Vector2.one * 100f;
            tooltip.localPosition = new(-50f, 100f);
            icon = new GameObject("BG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            icon.rectTransform.SetParent(tooltip, false);
            icon.gameObject.layer = uiLayer;
            icon.rectTransform.localScale = Vector3.one;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = Vector2.one / 2f;
            icon.rectTransform.sizeDelta = Vector2.one * 100f;
            icon.rectTransform.localPosition = Vector3.zero;
            icon.sprite = AssetFinder.FindOfTypeWithName<Sprite>("TooltipBG", true);
            icon.type = Image.Type.Sliced;
            icon.fillCenter = true;
            icon.pixelsPerUnitMultiplier = 1f;
            textui = new GameObject("Tmp", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            textui.rectTransform.SetParent(tooltip, false);
            textui.gameObject.layer = uiLayer;
            textui.rectTransform.localScale = Vector3.one;
            textui.rectTransform.anchorMin = textui.rectTransform.anchorMax = textui.rectTransform.pivot = Vector2.one / 2f;
            textui.rectTransform.sizeDelta = new(200f, 50f);
            textui.rectTransform.anchoredPosition3D = Vector3.zero;
            textui.font = BaldiFonts.ComicSans12.FontAsset();
            textui.fontSize = 12f;
            textui.text = "";
            textui.alignment = TextAlignmentOptions.Center;
            textui.color = Color.black;
            craftHUD.tooltipMan.ReflectionSetVariable("tooltipTmp", textui);
            craftHUD.tooltipMan.ReflectionSetVariable("tooltipRect", tooltip);
            craftHUD.tooltipMan.ReflectionSetVariable("tooltipBgRect", icon.rectTransform);

            craftHUD.cursorInit = craftHUD.gameObject.AddComponent<CursorInitiator>();
            craftHUD.cursorInit.cursorPre = Resources.FindObjectsOfTypeAll<CursorController>().Last(x => x.name == "CursorOrigin" && x.IsPrefab());
            craftHUD.cursorInit.graphicRaycaster = wrench.hudPre.GetComponent<GraphicRaycaster>();
            craftHUD.cursorInit.screenSize = new(620f, 360f);

            textui = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            textui.rectTransform.SetParent(baseImage, false);
            textui.gameObject.layer = uiLayer;
            textui.rectTransform.localScale = Vector3.one;
            textui.rectTransform.anchorMin = textui.rectTransform.anchorMax = textui.rectTransform.pivot = new(0.5f, 1f);
            textui.rectTransform.sizeDelta = new(300f, 30f);
            textui.rectTransform.anchoredPosition3D = Vector3.zero;
            textui.font = BaldiFonts.ComicSans24.FontAsset();
            textui.fontStyle = FontStyles.Bold;
            textui.fontSize = 24f;
            textui.text = "Invention Crafting";
            textui.alignment = TextAlignmentOptions.Top;
            var localizer = textui.gameObject.AddComponent<TextLocalizer>();
            localizer.key = "TinkererCraftHUD_Title";

            textui = new GameObject("Instructions", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            textui.rectTransform.SetParent(baseImage, false);
            textui.gameObject.layer = uiLayer;
            textui.rectTransform.localScale = Vector3.one;
            textui.rectTransform.anchorMin = textui.rectTransform.anchorMax = textui.rectTransform.pivot = Vector2.zero;
            textui.rectTransform.sizeDelta = new(300f, 20f);
            textui.rectTransform.anchoredPosition = Vector2.one * 10f;
            textui.font = BaldiFonts.ComicSans12.FontAsset();
            textui.fontSize = 12f;
            textui.text = @"Interact to Craft
Pause to Stop
ItemSlotLeft/ItemSlotRight to Select";
            textui.alignment = TextAlignmentOptions.BottomLeft;
            craftHUD.instructionsTxt = textui;

            textui = new GameObject("InventionDesc", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            textui.rectTransform.SetParent(baseImage, false);
            textui.gameObject.layer = uiLayer;
            textui.rectTransform.localScale = Vector3.one;
            textui.rectTransform.anchorMin = textui.rectTransform.anchorMax = textui.rectTransform.pivot = new(0f, 1f);
            textui.rectTransform.sizeDelta = new(290f, 150f);
            textui.rectTransform.anchoredPosition = new(15f, -85f);
            textui.font = BaldiFonts.ComicSans18.FontAsset();
            textui.fontSize = 18f;
            textui.enableAutoSizing = true;
            textui.fontSizeMin = 12f;
            textui.fontSizeMax = 18f;
            textui.text = "INSERT INVENTION DESC";
            textui.alignment = TextAlignmentOptions.Top;
            craftHUD.inventionDesc = textui;

            craftHUD.GetComponent<PlaneDistance>().ReflectionSetVariable("planeDistance", 0.31f);
            #endregion
#endif
            var tinkererDiploma = new ItemBuilder(Info)
                    .SetItemComponent<ITM_TinkererUnlock>()
                    .SetEnum("TinkererUnlockKey")
                    .SetNameAndDescription("Itm_TinkerneerUnlock", "Desc_TinkerneerUnlock")
                    .SetShopPrice(3000)
                    .SetGeneratorCost(75)
                    .SetAsInstantUse()
                    .SetSprites(assetMan.Get<Sprite>("Items/TinkerneerWrench_Small"), assetMan.Get<Sprite>("Items/EngineeringDiploma"))
                    .SetMeta(ItemFlags.InstantUse, ["recchars:gifter_blacklist"])
                    .Build();
            ((ITM_TinkererUnlock)tinkererDiploma.item).wrench = assetMan.Get<ItemObject>("TinkerneerWrench");
            assetMan.Add<ItemObject>("TinkererUnlockItem", tinkererDiploma);
            wrench.tinkerneeringSnds = [
                assetMan.Get<SoundObject>("Items/Tinkerneering1"),
                assetMan.Get<SoundObject>("Items/Tinkerneering2"),
                assetMan.Get<SoundObject>("Items/Tinkerneering3")
            ];
            #region INVENTIONS
            TinkererScrapPart defaultScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "NullScrap", AssetFinder.FindOfTypeWithName<Sprite>("NoItem_Transparent", true)),
                foodScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Junk Food", assetMan.Get<Sprite>("ScrapParts/JunkFood"), assetMan.Get<SoundObject>("Salvaging/JunkFood"), 99),
                drinkScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Empty Canister", assetMan.Get<Sprite>("ScrapParts/EmptyDrink"), assetMan.Get<SoundObject>("Salvaging/EmptyCanister"), 99),
                zestyScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Zesty Bar Part", assetMan.Get<Sprite>("ScrapParts/ZestyJunk"), assetMan.Get<SoundObject>("Salvaging/ZestyPiece"), 9),
                techScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Scrap Scrap", assetMan.Get<Sprite>("ScrapParts/Tech"), assetMan.Get<SoundObject>("Salvaging/ScrapScrap"), 99),
                soundScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Audio Scrap", assetMan.Get<Sprite>("ScrapParts/Sound"), assetMan.Get<SoundObject>("Salvaging/SoundParts"), 18),
                teleporterScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Teleporter Frag", assetMan.Get<Sprite>("ScrapParts/TeleporterFrags"), assetMan.Get<SoundObject>("Salvaging/TeleporterFrags"), 9),
                bootsScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Clothing Scrap", assetMan.Get<Sprite>("ScrapParts/Clothing"), assetMan.Get<SoundObject>("Salvaging/Clothing"), 99),
                stretchyScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Rubber Scrap", assetMan.Get<Sprite>("ScrapParts/Rubber"), assetMan.Get<SoundObject>("Salvaging/RubberPiece"), 64),
                sharpScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Sharp Frags", assetMan.Get<Sprite>("ScrapParts/Sharp"), assetMan.Get<SoundObject>("Salvaging/SharpFrags"), 9),
                plasticScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Plastic Parts", assetMan.Get<Sprite>("ScrapParts/Plastic"), assetMan.Get<SoundObject>("Salvaging/PlasticParts"), 32),
                quarterScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Shiny Quarter", assetMan.Get<Sprite>("ScrapParts/Quarter"), assetMan.Get<SoundObject>("Salvaging/QuarterFrags"), 25),
                padlockScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Padlock", assetMan.Get<Sprite>("ScrapParts/Padlock"), assetMan.Get<SoundObject>("Salvaging/Padlock"), 5),
                appleScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Used Up Apple", assetMan.Get<Sprite>("ScrapParts/Apple"), assetMan.Get<SoundObject>("Salvaging/UsedUpApple"), 5),
                glassScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Glass Frags", assetMan.Get<Sprite>("ScrapParts/GlassFrags"), assetMan.Get<SoundObject>("Salvaging/GlassFrags"), 32),
                woodScrap = ConstructionStuff.CreateTinkererScrapPart(Info, "Wood Parts", assetMan.Get<Sprite>("ScrapParts/WoodParts"), assetMan.Get<SoundObject>("Salvaging/WoodParts"), 99);
            foodScrap.nameKey = "ScrpPart_Food"; foodScrap.descKey = "ScrpPartDesc_Food"; foodScrap.specificTags = ["food"];
            drinkScrap.nameKey = "ScrpPart_Drink"; drinkScrap.descKey = "ScrpPartDesc_Drink"; drinkScrap.specificTags = ["drink"];
            zestyScrap.nameKey = "ScrpPart_ZestyBar"; zestyScrap.descKey = "ScrpPartDesc_ZestyBar"; zestyScrap.specificItems = [Items.ZestyBar];
            techScrap.nameKey = "ScrpPart_Technology"; techScrap.descKey = "ScrpPartDesc_Technology"; techScrap.specificTags = ["technology"]; techScrap.specificItems = [Items.Boots]; // "Techno" Boots
            soundScrap.nameKey = "ScrpPart_Noise"; soundScrap.descKey = "ScrpPartDesc_Noise"; soundScrap.specificTags = ["makes_noise"]; soundScrap.specificItems = [Items.Tape];
            teleporterScrap.nameKey = "ScrpPart_Teleporter"; teleporterScrap.descKey = "ScrpPartDesc_Teleporter"; teleporterScrap.specificItems = [Items.Teleporter]; teleporterScrap.specificTags = ["playablechars_tinkererscrapparts:teleporterfrags"];
            bootsScrap.nameKey = "ScrpPart_Cloth"; bootsScrap.descKey = "ScrpPartDesc_Cloth"; bootsScrap.specificTags = ["clothing"];
            stretchyScrap.nameKey = "ScrpPart_Rubber"; stretchyScrap.descKey = "ScrpPartDesc_Rubber"; stretchyScrap.specificItems = [Items.ReachExtender];
            sharpScrap.nameKey = "ScrpPart_Sharp"; sharpScrap.descKey = "ScrpPartDesc_Sharp"; sharpScrap.specificTags = ["sharp"];
            plasticScrap.nameKey = "ScrpPart_Plastic"; plasticScrap.descKey = "ScrpPartDesc_Plastic"; plasticScrap.specificTags = ["playablechars_tinkererscrapparts:plastic"];
            quarterScrap.nameKey = "ScrpPart_Quarter"; quarterScrap.descKey = "ScrpPartDesc_Quarter"; quarterScrap.specificItems = [Items.Quarter];
            padlockScrap.nameKey = "ScrpPart_SwingDoorLock"; padlockScrap.descKey = "ScrpPartDesc_SwingDoorLock"; padlockScrap.specificItems = [Items.DoorLock];
            appleScrap.nameKey = "ScrpPart_Apple"; appleScrap.descKey = "ScrpPartDesc_Apple"; appleScrap.specificItems = [Items.Apple];
            glassScrap.nameKey = "ScrpPart_Glass"; glassScrap.descKey = "ScrpPartDesc_Glass"; glassScrap.specificTags = ["playablechars_tinkererscrapparts:glassfrags"];
            woodScrap.nameKey = "ScrpPart_Wood"; woodScrap.descKey = "ScrpPartDesc_Wood"; woodScrap.specificTags = ["playablechars_tinkererscrapparts:woodparts"];

            GameObject testInvention = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testInvention.transform.localScale = Vector3.one*3f;
            //Destroy(testInvention.GetComponent<Collider>());
            testInvention.GetComponent<Collider>().isTrigger = true;
            //Instantiate(Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "Table_Test"), Vector3.down * 5f, default(Quaternion), testInvention.transform);
            Instantiate(Resources.FindObjectsOfTypeAll<GameObject>().ToList().Last(x => x.name == "TapePlayer" && x.IsPrefab()).transform.GetComponentInChildren<SpriteRenderer>(), testInvention.transform, worldPositionStays: false);
            testInvention.name = "Handmade Tape Player";
            testInvention.CreateTinkerneeringObject<TestInvention>("PlayableCharsInvention_HandmadeTapePlayer", "PlayableCharsInventionDesc_HandmadeTapePlayer", 
                acceptables: [new TinkererScrapPartCraftInfo(padlockScrap, 1), new(soundScrap, 1), new(quarterScrap, 2)]); // [ItemMetaStorage.Instance.FindByEnum(Items.Tape).value, ItemMetaStorage.Instance.FindByEnum(Items.DoorLock).value, ItemMetaStorage.Instance.FindByEnum(Items.Quarter).value]
            testInvention.GetComponent<TestInvention>().render = testInvention.GetComponentInChildren<SpriteRenderer>();
            testInvention.GetComponent<TestInvention>().render.sprite = assetMan.Get<Sprite>("Inventions/TapeQuarterPlayerOpen");
            //testInvention.GetComponent<TestInvention>().render.material = Resources.FindObjectsOfTypeAll<Material>().ToList().Find(x => x.name == "Lit_SpriteStandard_Billboard");
            testInvention.GetComponent<TestInvention>().render.transform.localPosition = Vector3.down * 0.5f;
            testInvention.GetComponent<TestInvention>().insertTape = Resources.FindObjectsOfTypeAll<SoundObject>().Last(x => x.name == "TapeInsert" && x.IsPrefab());
            testInvention.GetComponent<TestInvention>().audMan = testInvention.AddComponent<AudioManager>();
            testInvention.GetComponent<TestInvention>().audMan.audioDevice = testInvention.AddComponent<AudioSource>();
            testInvention.GetComponent<TestInvention>().audMan.audioDevice.playOnAwake = false;
            testInvention.GetComponent<TestInvention>().audMan.audioDevice.dopplerLevel = 0f;
            testInvention.GetComponent<TestInvention>().audMan.audioDevice.spatialBlend = 1f;
            testInvention.GetComponent<TestInvention>().audMan.audioDevice.rolloffMode = AudioRolloffMode.Linear;
            testInvention.GetComponent<TestInvention>().closedSpr = assetMan.Get<Sprite>("Inventions/TapeQuarterPlayerClosed");
            testInvention.GetComponent<TestInvention>().playSpr = assetMan.Get<Sprite>("Inventions/TapeQuarterPlayerOpen");
            GameObject fakestudentInvent = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fakestudentInvent.GetComponent<SphereCollider>().isTrigger = true;
            fakestudentInvent.GetComponent<SphereCollider>().radius = 2f;
            Instantiate(Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "TapePlayer").transform.GetComponentInChildren<SpriteRenderer>(), fakestudentInvent.transform, worldPositionStays: false);
            fakestudentInvent.name = "Studentcrow";
            fakestudentInvent.CreateTinkerneeringObject<FakeStudentInvention>("PlayableCharsInvention_Studentcrow", "PlayableCharsInventionDesc_Studentcrow", 
                acceptables: [new(foodScrap, 10), new(woodScrap, 2)]); // [ItemMetaStorage.Instance.FindByEnum(Items.NanaPeel).value, ItemMetaStorage.Instance.FindByEnum(Items.NanaPeel).value, ItemMetaStorage.Instance.FindByEnum(Items.Scissors).value]
            fakestudentInvent.gameObject.layer = 0;
            SpriteRenderer rend = fakestudentInvent.GetComponentInChildren<SpriteRenderer>();
            rend.sprite = assetMan.Get<Sprite>("Inventions/StudentcrowFake");
            rend.transform.localPosition = Vector3.down * 1f;
            GameObject realstudentInvent = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            realstudentInvent.GetComponent<SphereCollider>().isTrigger = true;
            realstudentInvent.GetComponent<SphereCollider>().radius = 2f;
            realstudentInvent.name = "Studentcrow Real";
            Instantiate(Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "TapePlayer").transform.GetComponentInChildren<SpriteRenderer>(), realstudentInvent.transform, worldPositionStays: false);
            realstudentInvent.CreateTinkerneeringObject<RealStudentInvention>("PlayableCharsInvention_StudentcrowReal", "PlayableCharsInventionDesc_StudentcrowReal", 
                acceptables: [new(foodScrap, 5), new(zestyScrap, 3), new(woodScrap, 2), new(plasticScrap, 3)]); // [ItemMetaStorage.Instance.FindByEnum(Items.NanaPeel).value, ItemMetaStorage.Instance.FindByEnum(Items.NanaPeel).value, ItemMetaStorage.Instance.FindByEnum(Items.Scissors).value, ItemMetaStorage.Instance.FindByEnum(Items.ZestyBar).value]
            realstudentInvent.gameObject.layer = 0;
            rend = realstudentInvent.GetComponentInChildren<SpriteRenderer>();
            rend.sprite = assetMan.Get<Sprite>("Inventions/StudentcrowReal");
            rend.transform.localPosition = Vector3.down * 1f;
            GameObject realstudentApple = Instantiate(realstudentInvent, MTM101BaldiDevAPI.prefabTransform, false);
            DestroyImmediate(realstudentApple.GetComponent<RealStudentInvention>());
            realstudentApple.name = "Studentcrow Apple";
            realstudentApple.CreateTinkerneeringObject<RealStudentInvention>("PlayableCharsInvention_StudentcrowApple", "PlayableCharsInventionDesc_StudentcrowApple", 
                acceptables: [new(foodScrap, 5), new(zestyScrap, 3), new(woodScrap, 2), new(plasticScrap, 3), new(appleScrap, 1)]); // [ItemMetaStorage.Instance.FindByEnum(Items.NanaPeel).value, ItemMetaStorage.Instance.FindByEnum(Items.Scissors).value, ItemMetaStorage.Instance.FindByEnum(Items.ZestyBar).value, ItemMetaStorage.Instance.FindByEnum(Items.Apple).value]
            realstudentApple.gameObject.layer = 0;
            realstudentApple.GetComponent<RealStudentInvention>().Apple = true;
            GameObject bonusqGen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bonusqGen.ConvertToPrefab(true);
            bonusqGen.transform.localScale = Vector3.one * 3f;
            bonusqGen.GetComponent<Collider>().isTrigger = true;
            bonusqGen.name = "Bonus Question Generator";
            Instantiate(Resources.FindObjectsOfTypeAll<GameObject>().ToList().Find(x => x.name == "TapePlayer").transform.GetComponentInChildren<SpriteRenderer>(), bonusqGen.transform, worldPositionStays: false);
            bonusqGen.CreateTinkerneeringObject<MathMachineRegen>("PlayableCharsInvention_BonusQGenerator", "PlayableCharsInventionDesc_BonusQGenerator",
                acceptables: [new(techScrap, 4), new(soundScrap, 1), new(drinkScrap, 1)]); // [ItemMetaStorage.Instance.FindByEnum(Items.Scissors).value, ItemMetaStorage.Instance.FindByEnum(Items.DietBsoda).value, ItemMetaStorage.Instance.FindByEnum(Items.AlarmClock).value]
            bonusqGen.GetComponent<MathMachineRegen>().render = bonusqGen.GetComponentInChildren<SpriteRenderer>();
            bonusqGen.GetComponent<MathMachineRegen>().render.sprite = assetMan.Get<Sprite>("Inventions/BonusGen");
            bonusqGen.GetComponent<MathMachineRegen>().render.transform.localPosition = Vector3.down * 0.5f;
            bonusqGen.GetComponent<MathMachineRegen>().audMan = bonusqGen.AddComponent<PropagatedAudioManager>();
            bonusqGen.GetComponent<MathMachineRegen>().audMan.audioDevice = bonusqGen.AddComponent<AudioSource>();
            bonusqGen.GetComponent<MathMachineRegen>().audMan.audioDevice.spatialBlend = 1f;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.audioDevice.playOnAwake = false;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.audioDevice.dopplerLevel = 0f;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.audioDevice.rolloffMode = AudioRolloffMode.Linear;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.audioDevice.maxDistance = 250f;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.pitchModifier = 1.5f;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.volumeModifier = 4f;
            bonusqGen.GetComponent<MathMachineRegen>().audMan.positional = true;
            disableSubtitles.SetValue(bonusqGen.GetComponent<MathMachineRegen>().audMan, true);
            bonusqGen.GetComponent<MathMachineRegen>().activeSpr = assetMan.Get<Sprite>("Inventions/BonusGenActive");
            bonusqGen.GetComponent<MathMachineRegen>().inactiveSpr = assetMan.Get<Sprite>("Inventions/BonusGen");
            bonusqGen.GetComponent<MathMachineRegen>().buzzSnd = Resources.FindObjectsOfTypeAll<SoundObject>().Last(x => x.name == "Elv_Buzz" && x.IsPrefab());
            GameObject hackomatic = Instantiate(AssetFinder.FindOfTypeWithName<GameButton>("GameButton", true), MTM101BaldiDevAPI.prefabTransform, false).gameObject;
            DestroyImmediate(hackomatic.GetComponent<GameButton>());
            DestroyImmediate(hackomatic.GetComponent<BoxCollider>());
            var meshrend = hackomatic.transform.GetComponentInChildren<MeshRenderer>(true);
            DestroyImmediate(meshrend.GetComponent<AudioManager>());
            DestroyImmediate(meshrend.GetComponent<AudioSource>());
            var hack = Instantiate(meshrend.material);
            hack.name = "HackOMatic_Uncolored";
            hack.SetMainTexture(assetMan.Get<Texture2D>("Inventions/HackOMaticFixture"));
            hack.SetTexture("_ColorGuide", assetMan.Get<Texture2D>("Inventions/HackOMaticFixture/ColorGuide"));
            meshrend.material = hack;
            hackomatic.name = "Hack-O-Matic";
            hackomatic.CreateTinkerneeringObject<HackOMatic>("PlayableCharsInvention_HackOMaticKit", "PlayableCharsInventionDesc_HackOMaticKit",
                acceptables: [new(teleporterScrap, 2), new(techScrap, 3), new(soundScrap, 2), new(drinkScrap, 1)]); /* [
                ItemMetaStorage.Instance.FindByEnum(Items.Teleporter).value,
                ItemMetaStorage.Instance.FindByEnum(Items.DoorLock).value,
                ItemMetaStorage.Instance.FindByEnum(Items.AlarmClock).value,
                ]*/
            var hackomaticComponent = hackomatic.GetComponent<HackOMatic>();
            hackomaticComponent.renderer = meshrend;
            hackomaticComponent.itemobjectPre = new ItemBuilder(Info)
                .SetNameAndDescription("Itm_HackOMatic", "Desc_HackOMatic")
                .SetSprites(assetMan.Get<Sprite>("Items/HackOMatic_Small"), assetMan.Get<Sprite>("Items/HackOMatic_Large"))
                .SetEnum("HackOMatic")
                .SetItemComponent<ITM_HackOMatic>()
                .SetMeta(ItemFlags.MultipleUse, ["technology"])
                .Build();
            ((ITM_HackOMatic)hackomaticComponent.itemobjectPre.item).pressSnd = AssetFinder.FindOfTypeWithName<SoundObject>("Sfx_Button_Press", true);
            rend = Resources.FindObjectsOfTypeAll<Pickup>().Last(x => x.IsPrefab()).itemSprite;
            SpecialItemObjectPatches.defaultPickupMat = rend.material;
            HackOMatic.GuideMaticLarge = Instantiate(rend.material);
            HackOMatic.GuideMaticLarge.name = "HackOMaticItemGuide_Large";
            HackOMatic.GuideMaticLarge.SetTexture("_ColorGuide", assetMan.Get<Texture2D>("Items/HackOMatic_Large/ColorGuide"));
            HackOMatic.GuideMaticLarge.MarkAsNeverUnload();
            var itmslotMan = Resources.FindObjectsOfTypeAll<ItemSlotsManager>().Last(x => x.IsPrefab());
            FieldInfo itemslot = AccessTools.DeclaredField(typeof(ItemSlotsManager), "itemIcon");
            Image itemslotImage = ((Image[])itemslot.GetValue(itmslotMan))[0];
            SpecialItemObjectPatches.defaultUIMat = itemslotImage.material;
            HackOMatic.GuideMaticSmall = Instantiate(itemslotImage.material);
            HackOMatic.GuideMaticSmall.name = "HackOMaticItemGuide_Small";
            HackOMatic.GuideMaticSmall.SetTexture("_ColorGuide", assetMan.Get<Texture2D>("Items/HackOMatic_Small/ColorGuide"));
            HackOMatic.GuideMaticSmall.MarkAsNeverUnload();
            #endregion INVENTIONS
            GameObject magic = Instantiate(ItemMetaStorage.Instance.FindByEnum(Items.Bsoda).value.item.gameObject, MTM101BaldiDevAPI.prefabTransform);
            magic.name = "MagicObjectPlayer";
            Destroy(magic.GetComponent<ITM_BSODA>());
            magic.AddComponent<ITM_MagicWandMagical>().entity = magic.GetComponent<Entity>();
            magic.GetComponent<ITM_MagicWandMagical>().spriteRenderer = magic.transform.Find("RendereBase").GetComponentInChildren<SpriteRenderer>();
            magic.GetComponent<ITM_MagicWandMagical>().spriteRenderer.sprite = assetMan.Get<Sprite>("Items/MagicalStudentWand_Projectile");
            magic.GetComponent<ITM_MagicWandMagical>().wandBreak = Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Last(x => x.name == "BAL_Break");
            magic.GetComponent<ITM_MagicWandMagical>().wandPrep = assetMan.Get<SoundObject>("Items/MagicalWandPrep");
            magic.GetComponent<ITM_MagicWandMagical>().wandUse = assetMan.Get<SoundObject>("Items/MagicalWandUse");
            magic.ConvertToPrefab(true);
            magic.layer = LayerMask.NameToLayer("StandardEntities");
            Destroy(magic.transform.Find("RendereBase").Find("Particles").gameObject);
            assetMan.Add<ItemObject>("MagicalWandTimesCharacter", new ItemBuilder(Info)
                .SetItemComponent(magic.GetComponent<ITM_MagicWandMagical>())
                .SetEnum("MagicalWandTimesCharacter")
                .SetNameAndDescription("Itm_MagicWand", "Desc_MagicWand")
                .SetShopPrice(int.MaxValue)
                .SetGeneratorCost(int.MaxValue)
                .SetSprites(assetMan.Get<Sprite>("Items/MagicalStudentWand_Small"), assetMan.Get<Sprite>("Items/MagicalStudentWand_Large"))
                .SetMeta(ItemFlags.MultipleUse | ItemFlags.CreatesEntity | ItemFlags.Persists | ItemFlags.Unobtainable, ["CharacterItemImportant", "recchars:gifter_blacklist"])
                .Build());

            OpuntiaController.spikeBurstSnd = assetMan.Get<SoundObject>("Opuntia/SpikeBurst");
            OpuntiaController.bloomSnd = assetMan.Get<SoundObject>("Opuntia/BloomEffect");
            OpuntiaController.bounceSnd = assetMan.Get<SoundObject>("Opuntia/Bounce");

            GameObject rendererObj = new GameObject("SpikeBurst");
            rendererObj.transform.SetParent(MTM101BaldiDevAPI.prefabTransform, false);
            ParticleSystem particle = rendererObj.AddComponent<ParticleSystem>();
            var main = particle.main;
            main.duration = 1f;
            main.maxParticles = 5;
            main.startLifetime = 0.3f;
            main.startSpeed = 10f;
            main.startSize = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.useUnscaledTime = false;
            main.playOnAwake = false;
            main.startColor = Color.white;
            main.simulationSpeed = 5f;
            main.loop = false;
            main.emitterVelocityMode = ParticleSystemEmitterVelocityMode.Transform;
            main.cullingMode = ParticleSystemCullingMode.Automatic;
            main.ringBufferMode = ParticleSystemRingBufferMode.Disabled;
            main.startRotation3D = true;
            main.startRotationY = 90f;

            var emission = particle.emission;
            emission.rateOverTime = 100f;

            var shape = particle.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.arcMode = ParticleSystemShapeMultiModeValue.Loop;
            shape.arcSpread = 0f;
            shape.arcSpeed = 1f;
            shape.radius = 1f;
            shape.radiusThickness = 1f;
            shape.radiusSpread = 1f;
            shape.scale = Vector3.right + Vector3.up;
            shape.rotation = Vector3.right * 90f;

            var render = particle.gameObject.GetComponent<ParticleSystemRenderer>();
            render.renderMode = ParticleSystemRenderMode.Billboard;
            var particlemat = Instantiate(Resources.FindObjectsOfTypeAll<Material>().ToList().Find(x => x.name == "DustTest"));
            particlemat.name = "CactiSpikes";
            particlemat.SetMainTexture(assetMan.Get<Texture2D>("Opuntia/SpikeTex"));
            render.SetMaterial(particlemat);
            render.normalDirection = 1f;
            render.sortMode = ParticleSystemSortMode.Distance;
            render.alignment = ParticleSystemRenderSpace.View;
            render.minParticleSize = 0f;
            render.maxParticleSize = 0.5f;
            render.SetActiveVertexStreams([ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.Center]);
            OpuntiaController.spikeBurstPre = particle;

            rendererObj = new GameObject("BloomParticles");
            rendererObj.transform.SetParent(MTM101BaldiDevAPI.prefabTransform, false);
            particle = rendererObj.AddComponent<ParticleSystem>();
            main = particle.main;
            main.duration = 5f;
            main.maxParticles = 4;
            main.startLifetime = 3f;
            main.startSpeed = 0.1f;
            main.startSize = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.useUnscaledTime = false;
            main.playOnAwake = false;
            main.simulationSpeed = 1f;
            main.loop = true;
            main.emitterVelocityMode = ParticleSystemEmitterVelocityMode.Transform;
            main.cullingMode = ParticleSystemCullingMode.Automatic;
            main.ringBufferMode = ParticleSystemRingBufferMode.Disabled;
            main.gravityModifier = 0.15f;

            emission = particle.emission;
            emission.rateOverTime = .5f;

            shape = particle.shape;
            shape.shapeType = ParticleSystemShapeType.BoxEdge;
            shape.position = Vector3.up * 0.5f;
            shape.scale = new Vector3(0.5f, 0.1f, 0.5f);

            render = particle.gameObject.GetComponent<ParticleSystemRenderer>();
            render.renderMode = ParticleSystemRenderMode.Billboard;
            particlemat = Instantiate(Resources.FindObjectsOfTypeAll<Material>().ToList().Find(x => x.name == "DustTest"));
            particlemat.name = "CactiSpores";
            particlemat.SetMainTexture(assetMan.Get<Texture2D>("Opuntia/SporeTex"));
            render.SetMaterial(particlemat);
            render.normalDirection = 1f;
            render.sortMode = ParticleSystemSortMode.None;
            render.alignment = ParticleSystemRenderSpace.View;
            render.minParticleSize = 0f;
            render.maxParticleSize = 0.5f;
            render.SetActiveVertexStreams([ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.Center]);
            OpuntiaController.bloomingPre = particle;

            rendererObj = new GameObject("OputinaAudMan");
            rendererObj.transform.SetParent(MTM101BaldiDevAPI.prefabTransform, false);
            OpuntiaController.audManPre = rendererObj.AddComponent<PropagatedAudioManager>();
            OpuntiaController.audManPre.audioDevice = rendererObj.AddComponent<AudioSource>();
            OpuntiaController.audManPre.audioDevice.spatialBlend = 1f;
            OpuntiaController.audManPre.audioDevice.playOnAwake = false;
            OpuntiaController.audManPre.audioDevice.dopplerLevel = 0.5f;
            OpuntiaController.audManPre.audioDevice.rolloffMode = AudioRolloffMode.Linear;
            disableSubtitles.SetValue(OpuntiaController.audManPre, true);
            _pitchscaleType.SetValue(OpuntiaController.audManPre, TimeScaleType.Player);


            yield return "Adding new characters";
            new PlayableCharacterBuilder<PlayableRandomizer>(Info)
                .SetNameAndDesc("Random Playable", "Desc_RandomPlayable")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Random"))
                .SetFlags(PlayableFlags.Special)
                .Build();
            var _default = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info)
                .SetNameAndDesc("The Default", "Desc_Default")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Default"))
                .SetStats(maxslots: 9)
                .Build();
            var predicted = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info)
                .SetNameAndDesc("The Predicted Fanon", "Desc_Predicted")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Fanon"))
                .SetStats(s: 3, w: 10f, r: 16, maxslots: 5)
                .SetTags("specialguest")
                .Build();
            var predicted2 = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info, Chainloader.PluginInfos.ContainsKey("pixelguy.pixelmodding.baldiplus.bbextracontent"))
                .SetNameAndDesc("The Predicted Fanon [Times]", "Desc_PredictedBBT")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/FanonBBT"))
                .SetStats(s: 3, maxslots: 5)
                .Build();
            var glitched = new PlayableCharacterBuilder<CYLN_LOONComponent>(Info, unlockedCylnLoon)
                .SetNameAndDesc("CYLN_LOON", "Desc_LOON")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Cylnloon"))
                .SetStats(s: 2, w: 24f, r: 48f, sd: 25f, sr: 15, sm: 200f, maxslots: 3)
                .SetFlags(PlayableFlags.None)
                .SeparatePrefab()
                .Build();
            glitched.prefab.gameObject.GetComponent<CapsuleCollider>().radius = 1f;
            var partyman = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info, false) // Todo: Ability overhaul
                .SetNameAndDesc("The Partygoer", "Desc_Partygoer") // SCRAPPED IDEA: Party Bash\nBy finding the necessary items to host, you can host a party any room! But can alert Baldi after doing so...
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Partygoer"))
                .SetStats(s: 6, w: 19f, r: 26f, sm: 90f, sr: 15f)
                .SetStartingItems(assetMan.Get<ItemObject>("PresentUnwrapped"))
                .SetTags("logical")
                .Build();
            var bullyman = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info, false)
                .SetNameAndDesc("The Troublemaker", "Desc_Troublemaker") // SCRAPPED IDEA: Schemes of Naught\nIncreases the detention timer, allows the player to get past through Its a Bully with no items at all, and BSODA duration is increased.
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Troublemaker"))
                .SetStats(s: 3, r: 28f, sm: 110f, maxslots: 5)
                .SetFlags(PlayableFlags.None)
                .SetStartingItems(ItemMetaStorage.Instance.FindByEnum(Items.ZestyBar).value, ItemMetaStorage.Instance.FindByEnum(Items.ZestyBar).value)
                //.SeparatePrefab()
                .Build();
            //bullyman.prefab.gameObject.GetComponent<CapsuleCollider>().radius = 2.85f;
            var thinker = new PlayableCharacterBuilder<ThinkerAbility>(Info, false)
                .SetNameAndDesc("The Thinker", "Desc_Thinker")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Thinker"))
                .SetStats(s: 3, w: 25f, r: 25f, sm: 0f, maxslots: 6)
                .SetFlags(PlayableFlags.None)
                .SetTags("logical")
                .Build();
            ThinkerAbility.musicManPre = Resources.FindObjectsOfTypeAll<CoreGameManager>().Last(x => x.GetInstanceID() >= 0).musicMan;
            var backpacker = new PlayableCharacterBuilder<BackpackerBackpack>(Info, false)
                .SetNameAndDesc("The Backpacker", "Desc_Backpacker")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Backpacker"))
                .SetStats(s: 5, w: 19f, r: 31f, sd: 5f, sr: 15f, sm: 50f)
                .SetFlags(PlayableFlags.ContainsStartingItem)
                // there are 16 slots in total...
                //.SeparatePrefab()
                .Build();
            //backpacker.prefab.gameObject.GetComponent<CapsuleCollider>().radius = 2.5f;
            var tails = new PlayableCharacterBuilder<TinkererManagerComponent>(Info, false)
                .SetNameAndDesc("The Tinkerneer", "Desc_Tinkerneer")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Tinkerneer"))
                .SetStats(s: 6, w: 18f, r: 28f, sd: 18f, sr: 28f, maxslots: 8)
                .SetFlags(PlayableFlags.None)
                .SetStartingItems(assetMan.Get<ItemObject>("TinkerneerWrench"))
                .Build();
            var thetestjr = new PlayableCharacterBuilder<TestSubjectMan>(Info, false)
                .SetNameAndDesc("The Test Subject", "Desc_TestSubject")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/TestSubject"))
                .SetStats(w: 40f, r: 30f, sm: 0f, maxslots: 9)
                .SetFlags(PlayableFlags.None)
                .SeparatePrefab()
                .Build();
            thetestjr.prefab.gameObject.GetComponent<CapsuleCollider>().radius = 1.5f;
            var shitass = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info, false)
                .SetNameAndDesc("The Speedrunner", "Desc_Speedrunner")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Speedrunner"))
                .SetStats(s: 1, w: 34f, r: 52f, sd: 30f, sr: 10f, sm: 200f, maxslots: 3)
                .SetFlags(PlayableFlags.Abilitiless)
                .Build();
            var magical = new PlayableCharacterBuilder<PlayableCharacterComponent>(Info, false)
                .SetNameAndDesc("Magical Student", "Desc_Magical")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/MagicalStudent"))
                .SetStats(s: 4, w: 16, r: 16, sm: 0f, maxslots: 5)
                .SetStartingItems(assetMan.Get<ItemObject>("MagicalWandTimesCharacter"))
                .SetTags("specialguest")
                .Build();
            var plantgal = new PlayableCharacterBuilder<OpuntiaController>(Info, false)
                .SetNameAndDesc("The Opuntia", "Desc_Opuntia")
                .SetPortrait(assetMan.Get<Sprite>("Portrait/Opuntia"))
                .SetStats(s: 4, sd: 15f)
                .SetTags("plant")
                .Build();
            extraSave = new(_default);
            yield return "Creating select screen";
            /*GameObject screen = Instantiate(FindObjectsOfType<GameObject>(true).ToList().Find(x => x.name == "PickChallenge"));
            screen.ConvertToPrefab(false);
            screen.transform.Find("BackButton").gameObject.SetActive(false);
            screen.transform.Find("Speedy").gameObject.SetActive(false);
            screen.transform.Find("Stealthy").gameObject.SetActive(false);
            screen.transform.Find("Grapple").gameObject.SetActive(false);
            screen.transform.Find("ModeText").GetComponent<TextLocalizer>().enabled = false;
            screen.AddComponent<CharacterSelectScreen>().portrait = new GameObject("Portrait", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            screen.GetComponent<CharacterSelectScreen>().portrait.rectTransform.SetParent(screen.transform);
            screen.GetComponent<CharacterSelectScreen>().portrait.rectTransform.localPosition = new Vector3(0f, -90f, 0f);
            screen.GetComponent<CharacterSelectScreen>().portrait.rectTransform.localScale = Vector3.one;
            screen.GetComponent<CharacterSelectScreen>().desctext = screen.transform.Find("ModeText").GetComponent<TextMeshProUGUI>();
            screen.GetComponent<CharacterSelectScreen>().desctext.enableAutoSizing = true;
            screen.GetComponent<CharacterSelectScreen>().desctext.rectTransform.localPosition = new Vector3(0f, 135f, 0f);
            screen.GetComponent<CharacterSelectScreen>().nametext = Instantiate(FindObjectsOfType<GameObject>(true).ToList().Find(x => x.name == "PickMode").transform.Find("MainNew"), screen.transform).GetComponent<TextMeshProUGUI>();
            screen.GetComponent<CharacterSelectScreen>().nametext.gameObject.SetActive(true);
            screen.GetComponent<CharacterSelectScreen>().nametext.rectTransform.localPosition = new Vector3(0f, 155f, 0f);
            screen.GetComponent<CharacterSelectScreen>().nametext.enableAutoSizing = true;
            Destroy(screen.GetComponent<CharacterSelectScreen>().nametext.GetComponent<StandardMenuButton>());
            screen.GetComponent<CharacterSelectScreen>().nametext.GetComponent<TextLocalizer>().enabled = false;
            assetMan.Add<GameObject>("CharSelectScreen", screen);*/

            var buggedOut = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("CYLNLOONLastChance")
                .SetValueCap(2) // Too overpowered for four to exist, reduced to two.
                .SetDuplicateOddsMultiplier(0.05f)
                .SetSprite(assetMan.Get<Sprite>("Stickers/Buggedout"))
                .Build();
            var throwDecrease = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("CYLNLOONThrowableRespawn")
                .SetValueCap(5)
                .SetDuplicateOddsMultiplier(0.25f)
                .SetSprite(assetMan.Get<Sprite>("Stickers/Throw--"))
                .Build();
            buggedOut.playableCharacter = throwDecrease.playableCharacter = glitched;
            var destabilizer = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("TestSubjectPenalty")
                .SetValueCap(4)
                .SetDuplicateOddsMultiplier(0.35f)
                .SetSprite(assetMan.Get<Sprite>("Stickers/Destabilizer"))
                .Build();
            var timebender = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("TestSubjectTimeBender")
                .SetValueCap(1)
                .SetDuplicateOddsMultiplier(0.001f) // No committing fraud in the halls.
                .SetSprite(assetMan.Get<Sprite>("Stickers/TimeBender"))
                .Build();
            destabilizer.playableCharacter = timebender.playableCharacter = thetestjr;
            var smarterCogs = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("ThinkerSmarterSolve")
                .SetDuplicateOddsMultiplier(0.3f)
                .SetSprite(assetMan.Get<Sprite>("Stickers/SmarterCogs"))
                .Build();
            var fasterThinking = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("ThinkerQuickSolve")
                .SetDuplicateOddsMultiplier(0.3f)
                .SetSprite(assetMan.Get<Sprite>("Stickers/FasterThinking"))
                .Build();
            smarterCogs.playableCharacter = fasterThinking.playableCharacter = thinker;
            var solarstorage = new StickerBuilder<PlayableCharacterStickerData>(Info)
                .SetEnum("OpuntiaPhotosynthesisBoost")
                .SetDuplicateOddsMultiplier(0.1f)
                .SetSprite(assetMan.Get<Sprite>("Stickers/SolarStorage"))
                .Build();
            solarstorage.playableCharacter = plantgal;
            assetMan.AddRange([
                buggedOut, throwDecrease,
                destabilizer, timebender,
                smarterCogs, fasterThinking,
                solarstorage,

                ], [
                    "buggedout", "throw--",
                    "Destabilizer", "TimeBender",
                    "SmarterCogs", "FasterThinking",
                    "SolarStorage",
                    ]);

            yield return "Doing the rest of contents";
            GeneratorManagement.Register(this, GenerationModType.Base, (title, num, scene) =>
            {
                switch (scene.nameKey)
                {
                    default:
                        scene.GetCustomLevelObjects()?.Do(lvl =>
                        {
                            if (lvl.IsModifiedByMod(Info)) return;
                            lvl.SetCustomModValue(Info, "randomizeralways", false);
                            lvl.MarkAsModifiedByMod(Info);
                        });
                        break;
                    case "Level_EndlessLooped":
                        scene.GetCustomLevelObjects()?.Do(lvl =>
                        {
                            if (lvl.IsModifiedByMod(Info)) return;
                            lvl.SetCustomModValue(Info, "randomizeralways", true);
                            lvl.MarkAsModifiedByMod(Info);
                        });
                        break;
                }
            });
            var lvl2 = SceneObjectMetaStorage.Instance.Find(scene => scene.tags.Contains("main") && scene.value.manager is MainGameManager && scene.title == "F2" && scene.number == 1);
            GeneratorManagement.Register(this, GenerationModType.Addend, (name, num, ld) =>
            {
                var meta = ld.GetMeta();
                if (meta != null && (meta.tags.Contains("main") || meta.tags.Contains("found_on_main") || meta.tags.Contains("endless") || meta.tags.Contains("arcade")))
                    ld.shopItems = ld.shopItems.AddToArray(new() { selection = tinkererDiploma, weight = 80 });
                if (ld.manager is MainGameManager or EndlessGameManager)
                {
                    var presentt = assetMan.Get<ItemObject>("PresentUnwrapped");
                    foreach (var level in ld.GetCustomLevelObjects())
                    {
                        if (!level.IsModifiedByMod(Info)) // Endless Mode level objects reuses Hide and Seek Mode level objects
                        {
                            level.forcedItems.AddRange([presentt, presentt]);
                            level.MarkAsModifiedByMod(Info);
                        }
                    }
                    ld.potentialStickers = ld.potentialStickers.AddRangeToArray([
                        new(buggedOut.sticker, 10),
                        new(throwDecrease.sticker, 90),
                        new(destabilizer.sticker, 50),
                        new(smarterCogs.sticker, 130),
                        new(fasterThinking.sticker, 130),
                        new(solarstorage.sticker, 100),
                        ]);
                    if (ld.levelNo != 0 && (ld.levelNo % 2) == 0)
                        ld.potentialStickers = ld.potentialStickers.AddToArray(new(timebender.sticker, 1));
                }
            });
            GeneratorManagement.Register(this, GenerationModType.Override, (name, num, ld) =>
            {
                if (ld == lvl2.value)
                {
                    foreach (var level in ld.GetCustomLevelObjects())
                    {
                        if (level.IsModifiedByMod(Info)) continue;
                        for (int i = 0; i < level.potentialSpecialRooms.Length; i++)
                        {
                            var room = level.potentialSpecialRooms[i];
                            if (questRooms.ContainsKey(room.selection))
                                room.selection = questRooms[room.selection];
                        }
                        level.MarkAsModifiedByMod(Info);
                    }
                }
            });
#if false
            if (Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.endlessfloors"))
                EndlessFloorsFuncs.ArcadeModeAdd();
#endif
            if (Chainloader.PluginInfos.ContainsKey("skid.librarylib"))
                yield return this.CreateAchievements();
            ModdedSaveSystem.AddSaveLoadAction(this, (isSave, path) =>
            {
                PlayableCharsSave filedata;
                PlayableCharsExtraSave extrasave;
                if (File.Exists(Path.Combine(path, "extraPlayablesSaveData.dat")) && !isSave)
                {
                    try
                    {
                        extrasave = JsonUtility.FromJson<PlayableCharsExtraSave>(RijndaelEncryption.Decrypt(File.ReadAllText(Path.Combine(path, "extraPlayablesSaveData.dat")), "PLAYABLECHARS_" + PlayerFileManager.Instance.fileName));
                    }
                    catch
                    {
                        extrasave = new PlayableCharsExtraSave();
                        extrasave.selectedChar = _default.name;
                        extrasave.charGUID = _default.info.Metadata.GUID;
                    }
                    PlayableCharacter[] array = playablesMetaStorage.FindAll(x => x.value.name.ToLower().Replace(" ", "") == extrasave.selectedChar.ToLower().Replace(" ", "") && x.value.info.Metadata.GUID == extrasave.charGUID).ToValues();
                    extraSave = new(array.Length != 0 ? array.Last() : _default);
                }
                if (isSave)
                {
                    if (File.Exists(Path.Combine(path, "unlockedChars.dat"))) // Issue occured with Magical Student, addin' dis!
                        filedata = JsonUtility.FromJson<PlayableCharsSave>(RijndaelEncryption.Decrypt(File.ReadAllText(Path.Combine(path, "unlockedChars.dat")), "PLAYABLECHARS_" + PlayerFileManager.Instance.fileName));
                    else
                        filedata = new PlayableCharsSave();
                    filedata.modversion = 0;
                    filedata.cyln = glitched.unlocked ? true : unlockedCylnLoon;
                    filedata.partygoer = partyman.unlocked;
                    filedata.troublemaker = bullyman.unlocked;
                    filedata.thinker = thinker.unlocked;
                    filedata.backpacker = backpacker.unlocked;
                    filedata.tinkerneer = tails.unlocked;
                    filedata.testsubject = thetestjr.unlocked;
                    filedata.speedrunner = shitass.unlocked;
                    filedata.magical = magical.unlocked;
                    filedata.opuntia = plantgal.unlocked;
                    if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.playablecharacters.modded"))
                    {
                        if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.bcarnellchars"))
                        {
                            filedata.protagonist = playablesMetaStorage.Find(x => x.value.name == "The Main Protagonist").value.unlocked;
                            filedata.dweller = playablesMetaStorage.Find(x => x.value.name == "The Dweller").value.unlocked;
                        }
                    }
                    File.WriteAllText(Path.Combine(path, "unlockedChars.dat"), RijndaelEncryption.Encrypt(JsonUtility.ToJson(filedata), "PLAYABLECHARS_" + PlayerFileManager.Instance.fileName));
                    extrasave = new PlayableCharsExtraSave();
                    extrasave.selectedChar = extraSave.Item1.name;
                    extrasave.charGUID = extraSave.Item1.info.Metadata.GUID;
                    File.WriteAllText(Path.Combine(path, "extraPlayablesSaveData.dat"), RijndaelEncryption.Encrypt(JsonUtility.ToJson(extrasave), "PLAYABLECHARS_" + PlayerFileManager.Instance.fileName));
                }
                else if (File.Exists(Path.Combine(path, "unlockedChars.dat")))
                {
                    bool flag = true;
                    try
                    {
                        filedata = JsonUtility.FromJson<PlayableCharsSave>(RijndaelEncryption.Decrypt(File.ReadAllText(Path.Combine(path, "unlockedChars.dat")), "PLAYABLECHARS_" + PlayerFileManager.Instance.fileName));
                    }
                    catch
                    {
                        filedata = new PlayableCharsSave();
                        flag = false;
                    }

                    if (!flag)
                        return;

                    SetUnlockedCharacter(Info, "CYLN_LOON", unlockedCylnLoon ? true : filedata.cyln);
                    SetUnlockedCharacter(Info, "The Partygoer", filedata.partygoer);
                    SetUnlockedCharacter(Info, "The Troublemaker", filedata.troublemaker);
                    SetUnlockedCharacter(Info, "The Thinker", filedata.thinker);
                    SetUnlockedCharacter(Info, "The Backpacker", filedata.backpacker);
                    SetUnlockedCharacter(Info, "The Tinkerneer", filedata.tinkerneer);
                    SetUnlockedCharacter(Info, "The Test Subject", filedata.testsubject);
                    SetUnlockedCharacter(Info, "The Speedrunner", filedata.speedrunner);
                    SetUnlockedCharacter(Info, "Magical Student", filedata.magical);
                    SetUnlockedCharacter(Info, "The Opuntia", filedata.opuntia);

                    if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.playablecharacters.modded"))
                    {
                        //BepInEx.PluginInfo info = Chainloader.PluginInfos.GetValueSafe("alexbw145.baldiplus.playablecharacters.modded");
                        // Y'see? I cannot use the plugin from the modded part of this mod because it doesn't contain a save manager action (and also the serialized save data is internal, not public)
                        // so I wouldn't let anyone modify the save data contents.
                        if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.bcarnellchars"))
                        {
                            SetUnlockedCharacter(Info, "The Main Protagonist", filedata.protagonist);
                            SetUnlockedCharacter(Info, "The Dweller", filedata.dweller);
                        }
                    }
                }
            });
        }

        /// <summary>
        /// Unlocks a playable character
        /// </summary>
        /// <param name="info">The plugin that contains the character</param>
        /// <param name="charName">The name of the playable to unlock (not case sensitive)</param>
        public static void UnlockCharacter(BepInEx.PluginInfo info, string charName)
        {
            if (!MTM101BaldiDevAPI.SaveGamesEnabled || (CoreGameManager.Instance != null && !CoreGameManager.Instance.SaveEnabled)
                || PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == charName.ToLower().Replace(" ", "") && x.info == info) == null
                || PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == charName.ToLower().Replace(" ", "") && x.info == info).value.unlocked) return;
            if (SceneManager.GetActiveScene().name != "MainMenu")
                MusicManager.Instance.PlaySoundEffect(NewCharacterUnlocked);
            var characterToUnlock = PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == charName.ToLower().Replace(" ", "") && x.info == info);
            var unlockMan = Instantiate(PlayableUnlockedUI, null, false);
            DontDestroyOnLoad(unlockMan);
            unlockMan.portraitMan.sprite = characterToUnlock.value.sprselect;
            unlockMan.DoThang();
            characterToUnlock.value.unlocked = true;
            ModdedSaveSystem.CallSaveLoadAction(info.Instance, true, ModdedSaveSystem.GetCurrentSaveFolder(info.Instance));
        }

        internal static void TestUnlockUI()
        {
            MusicManager.Instance.PlaySoundEffect(NewCharacterUnlocked);
            var unlockMan = Instantiate(PlayableUnlockedUI, null, false);
            DontDestroyOnLoad(unlockMan);
            var randomguys = PlayableCharacterMetaStorage.Instance.All();
            unlockMan.portraitMan.sprite = randomguys[UnityEngine.Random.RandomRangeInt(0, randomguys.Length - 1)].value.sprselect;
            unlockMan.DoThang();
        }

        /// <summary>
        /// Set the character's unlocked status without calling the save action.
        /// </summary>
        /// <param name="info">The plugin that contains the character</param> <param name="charName">The character's name. (Not case sensitive)</param> <param name="unlocked">Set if the character is unlocked.</param>

        public static void SetUnlockedCharacter(BepInEx.PluginInfo info, string charName, bool unlocked) // I see you cheaters! You can't really unlock CYLN_LOON manually!
        {
            if (PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == charName.ToLower().Replace(" ", "") && x.info == info) != null)
                PlayableCharacterMetaStorage.Instance.Find(x => x.value.name.ToLower().Replace(" ", "") == charName.ToLower().Replace(" ", "") && x.info == info).value.unlocked = unlocked;
        }
    }

    public static class ConstructionStuff
    {
        internal static void CreateTinkerneeringObject<T>(this GameObject gobj, string name, string desc, RoomCategory rmcategory = RoomCategory.Null, params TinkererScrapPartCraftInfo[] acceptables) where T : TinkerneerObject
        => gobj.CreateTinkerneeringObject<T>(PlayableCharsPlugin.Instance.Info, name, desc, rmcategory, acceptables);

        /// <summary>
        /// Converts and makes the prefab an Tinkerer Object
        /// </summary>
        /// <typeparam name="T">The tinkerer component to use.</typeparam>
        /// <param name="gobj">The game object of the tinkerer component.</param> <param name="info">The plugin that you want to store for the object</param>
        /// <param name="name"></param> <param name="desc"></param> <param name="acceptables">The items required to invent and place a tinkerer component.</param>
        /// <param name="rmcategory">What category can this room be placed in. (Leave as <see cref="RoomCategory.Null"/> to make this component craftable anywhere.)</param>
        public static void CreateTinkerneeringObject<T>(this GameObject gobj, BepInEx.PluginInfo info, string name, string desc, RoomCategory rmcategory = RoomCategory.Null, params TinkererScrapPartCraftInfo[] acceptables) where T : TinkerneerObject
        {
            TinkerneerObject thing = gobj.AddComponent<T>();
            thing.localName = name;
            thing.localDesc = desc;
            thing.requiredItems = acceptables;
            thing.rm = rmcategory;
            thing.Info = info;
            gobj.ConvertToPrefab(true);
            ITM_TinkerneerWrench.TinkerneerObjectsPre.Add(thing.localName, thing);
        }

        /// <summary>
        /// Gets the metadata from the playable character
        /// </summary>
        /// <param name="me">The playable character scriptable object</param>
        /// <returns>The metadata from the playable character</returns>
        public static PlayableCharacterMetaData GetMeta(this PlayableCharacter me) => PlayableCharsPlugin.playablesMetaStorage.Get(me);
        /// <summary>
        /// Grabs the player's playable variables
        /// </summary>
        /// <param name="me">The player themself</param>
        /// <returns>The component that contains playable variables</returns>
        public static PlrPlayableCharacterVars GetPlayable(this PlayerManager me) => PlrPlayableCharacterVars.PlayerPlayables[me.playerNumber];

        internal static IEnumerator DelayMethod(this EnvironmentController me, Delegate method, float delay, params object[] parameters)
        {
            yield return new WaitForSecondsGlobalNPCTimescale(me, delay);
            method.DynamicInvoke(parameters);
            yield break;
        }

        public static TinkererScrapPart CreateTinkererScrapPart(PluginInfo info, string name, Sprite sprIcon, SoundObject snd = null, int maxCount = int.MaxValue)
        {
            TinkererScrapPart part = ScriptableObject.CreateInstance<TinkererScrapPart>();
            part.name = name;
            part.sprIcon = sprIcon;
            part.scrappedSnd = snd;
            part.maxCount = maxCount;
            TinkererScrapPartMetaStorage.Instance.Add(new(info, part));
            part.MarkAsNeverUnload();
            return part;
        }

        public static TinkererScrapPartMetaData GetMeta(this TinkererScrapPart key) => TinkererScrapPartMetaStorage.Instance.Get(key);
    }

    /// <summary>
    /// The playable character container
    /// </summary>
    public class PlayableCharacter : ScriptableObject
    {
        public BepInEx.PluginInfo info { get; private set; }
        /// <summary>
        /// The name of the character
        /// </summary>
        public new string name { get; private set; }
        /// <summary>
        /// The description of the character
        /// </summary>
        public string description { get; private set; }
        public Sprite sprselect { get; private set; }
        public PlayableFlags flags { get; private set; }
        //public string[] tags { get; private set; } = new string[0];

        /// <summary>
        /// The speed of the character
        /// </summary>
        public float walkSpeed = 16f;

        /// <summary>
        /// The speed of the character while running
        /// </summary>
        public float runSpeed = 24f;

        /// <summary>
        /// The amount of depletion while running
        /// </summary>
        public float staminaDrop = 10f;

        /// <summary>
        /// The amount of replenishing while resting
        /// </summary>
        public float staminaRise = 20f;

        /// <summary>
        /// The max stamina of the player
        /// </summary>
        public float staminaMax = 100f;

        /// <summary>
        /// Amount of max item slots that the character can contain
        /// </summary>
        public int slots = 5;

        /// <summary>
        /// Is the character unlocked?
        /// </summary>
        public bool unlocked { get; internal set; } = false;

        /// <summary>
        /// The starting items that the character can contain
        /// </summary>
        public ItemObject[] startingItems = new ItemObject[0];

        public PlayerManager prefab { get; internal set; }

        public Type componentType = typeof(PlayableCharacterComponent);

        public PlayableCharacter(BepInEx.PluginInfo Info, string n, string d, Sprite container, PlayableFlags f, bool unlockedfromStart = false)
        {
            info = Info;
            name = n;
            base.name = n;
            description = d;
            sprselect = container;
            flags = f;
            if (unlockedfromStart)
                flags |= PlayableFlags.UnlockedFromStart;
            else
                flags &= ~PlayableFlags.UnlockedFromStart;
            unlocked = unlockedfromStart;
        }

        public PlayableCharacter(BepInEx.PluginInfo Info, string n, string d, Sprite container, PlayableFlags f, Action<PlayerManager, bool> action, bool unlockedfromStart = false)
            : this (Info, n, d, container, f, unlockedfromStart)
        {
            OnInitAction = action;
        }

        //public void SetTags(string[] tagss) => tags = tagss;
        //public void AddTags(string[] tagss) => tags = tags.AddRangeToArray(tagss);

        // Arcade Mode stuff, be on the lookout for BBP new major update before I finish the entire mod!
        internal Action<PlayerManager, bool> OnInitAction { get; private set; }
        /// <summary>
        /// Amount of max item slots that the character can reach with the Item Slot+ upgrade
        /// </summary>
        [Range(0, 9)] public int maxSlots;
        //
    }

    [Flags]
    public enum PlayableFlags
    {
        /// <summary>
        /// This character has no necessary flags.
        /// </summary>
        None = 0,
        /// <summary>
        /// This character is unlocked from the start (CYLN_LOON does not count towards this as its unlock method is from BBCR)
        /// NOTE: This will be added automatically if the boolean `unlocked` is set to `true` during creation
        /// </summary>
        UnlockedFromStart = 1,
        /// <summary>
        /// // This character contains a starting item.
        /// </summary>
        ContainsStartingItem = 2,
        /// <summary>
        /// This character invokes something else after entering the game with them such as Random's randomizer
        /// </summary>
        Special = 4,
        /// <summary>
        /// This character does not contain one or more abilities
        /// </summary>
        Abilitiless = 8,
    }
    // Took this from the API
    public class PlayableCharacterBuilder<T> where T : PlayableCharacterComponent
    {
        private BepInEx.PluginInfo info;
        private string name = "Unknown";
        private string desc = "Who?";
        private Sprite portrait = PlayableCharsPlugin.assetMan.Get<Sprite>("Portrait/Placeholder");
        private PlayableFlags flags = PlayableFlags.Abilitiless;
        private bool unlockedFromStart = true;
        private PlayerManager prefab = PlayableCharsPlugin.assetMan.Get<PlayerManager>("PlayerPrefab");
        private bool prefabSeparate = false;
        private string[] tags = new string[0];
        private ItemObject[] startingItems = new ItemObject[0];
        private float walkSpeed = 16f;
        private float runSpeed = 24f;
        private float staminaDrop = 10f;
        private float staminaRise = 20f;
        private float staminaMax = 100f;
        private int slots = 5;
        private Action<PlayerManager, bool> action;
        private int maxSlots = 5;

        public PlayableCharacterBuilder(BepInEx.PluginInfo Info, bool unlocked = true)
        {
            info = Info;
            unlockedFromStart = unlocked;
        }

        public PlayableCharacter Build()
        {
            PlayableCharacter character = new PlayableCharacter(info, name, desc, portrait, flags, action, unlockedFromStart);
            character.walkSpeed = walkSpeed;
            character.runSpeed = runSpeed;
            character.staminaDrop = staminaDrop;
            character.staminaRise = staminaRise;
            character.staminaMax = staminaMax;
            character.slots = slots;
            character.maxSlots = maxSlots;
            character.startingItems = startingItems;
            character.prefab = prefabSeparate ? GameObject.Instantiate(prefab, MTM101BaldiDevAPI.prefabTransform) : prefab;
            if (prefabSeparate)
                character.prefab.gameObject.name = character.prefab.gameObject.name.Replace("(Clone)", $"_{name.Replace(" ", "")}");
            character.componentType = typeof(T);
            PlayableCharacterMetaStorage.Instance.Add(new PlayableCharacterMetaData(info, character, tags));
            return character;
        }

        public PlayableCharacterBuilder<T> SetNameAndDesc(string n, string d)
        {
            name = n;
            desc = d;
            return this;
        }

        public PlayableCharacterBuilder<T> SetPortrait(Sprite p)
        {
            portrait = p;
            return this;
        }

        /// <summary>
        /// Separates the PlayerManager prefab by duplicating the prefab itself. Useful for adjusting player hitboxes.
        /// </summary>
        /// <returns></returns>
        public PlayableCharacterBuilder<T> SeparatePrefab()
        {
            prefabSeparate = true;
            return this;
        }

        public PlayableCharacterBuilder<T> SetStartingItems(params ItemObject[] i)
        {
            if (i.Length <= 0) return this; // Who would do such thing to insert an empty item object array?
            startingItems = i;
            flags |= PlayableFlags.ContainsStartingItem;
            return this;
        }

        public PlayableCharacterBuilder<T> SetFlags(PlayableFlags f)
        {
            flags = f;
            if (startingItems.Length > 0)
                flags |= PlayableFlags.ContainsStartingItem;
            return this;
        }

        public PlayableCharacterBuilder<T> SetTags(params string[] t)
        {
            tags = t;
            return this;
        }

        /// <summary>
        /// Sets the stats for the playable character
        /// </summary>
        /// <param name="w">Walk speed</param>
        /// <param name="r">Run speed</param>
        /// <param name="sd">Amount of stamina depletion</param>
        /// <param name="sr">Amount of stamina regeneration</param>
        /// <param name="sm">Max amounts of stamina</param>
        /// <param name="s">Number of item slots</param>
        /// <returns></returns>
        public PlayableCharacterBuilder<T> SetStats(float w = 16f, float r = 24f, float sd = 10f, float sr = 20f, float sm = 100f, int s = 5)
        {
            walkSpeed = w;
            runSpeed = r;
            staminaDrop = sd;
            staminaRise = sr;
            staminaMax = sm;
            slots = s;
            maxSlots = s;
            return this;
        }

        /// <summary>
        /// Sets the stats for the playable character
        /// </summary>
        /// <param name="w">Walk speed</param>
        /// <param name="r">Run speed</param>
        /// <param name="sd">Amount of stamina depletion</param>
        /// <param name="sr">Amount of stamina regeneration</param>
        /// <param name="sm">Max amounts of stamina</param>
        /// <param name="s">Number of item slots</param>
        /// <param name="maxslots">Maxium amount of item slots that can only be reached with the Item Slot+ upgrade</param>
        /// <returns></returns>
        public PlayableCharacterBuilder<T> SetStats(int maxslots, float w = 16f, float r = 24f, float sd = 10f, float sr = 20f, float sm = 100f, int s = 5)
        {
            SetStats(w, r, sd, sr, sm, s);
            maxSlots = maxslots < 0 ? s : maxslots;
            return this;
        }

        /// <summary>
        /// Sets the action that gets invoked during game initialization
        /// </summary>
        /// <param name="Action">The function that gets invoked during game initialization (<see cref="bool"/> will be set to true if Endless Floors mode is active)</param>
        /// <returns></returns>
        public PlayableCharacterBuilder<T> SetInitializationAction(Action<PlayerManager, bool> Action)
        {
            action = Action;
            return this;
        }
    }
    // Also took this from the API
    public class PlayableCharacterMetaData : IMetadata<PlayableCharacter>
    {
        public PlayableFlags flags => value != null ? value.flags : PlayableFlags.None;

        public string nameLocalizationKey { get; private set; }

        public PlayerManager prefab => value?.prefab;

        public PlayableCharacter value { get; private set; }

        public List<string> _tags { get; private set; } = new List<string>();

        public BepInEx.PluginInfo info { get; private set; }
        public HashSet<string> tags => _tags.ToHashSet();

        public PlayableCharacterMetaData(BepInEx.PluginInfo info, PlayableCharacter character)
        {
            this.info = info;

            value = character;
            nameLocalizationKey = character.name;
        }

        public PlayableCharacterMetaData(BepInEx.PluginInfo info, PlayableCharacter character, string[] tags)
            : this(info, character)
        {
            _tags.AddRange(tags);
        }
    }
    // Also also took this from the API
    public class PlayableCharacterMetaStorage : BasicMetaStorage<PlayableCharacterMetaData, PlayableCharacter>
    {
        public static PlayableCharacterMetaStorage Instance => PlayableCharsPlugin.playablesMetaStorage;
    }

    [Serializable]
    internal class PlayableCharsSave
    {
        public byte modversion;

        [Header("Base Game")]
        public bool cyln;
        public bool partygoer;
        public bool troublemaker;
        public bool thinker;
        public bool backpacker;
        public bool tinkerneer;
        public bool testsubject;
        public bool speedrunner;
        public bool opuntia;

        [Header("Modded")]
        public bool protagonist;
        public bool dweller;
        public bool magical;
    }

    [Serializable]
    internal class PlayableCharsExtraSave
    {
        public string selectedChar, charGUID;
    }

    internal class PlayableCharsGame : ModdedSaveGameIOJson<PlayableCharsGameJSON> // I could've done IOJson before but I was stupid and went with IOBinary instead.
    {
        public override BepInEx.PluginInfo pluginInfo => PlayableCharsPlugin.Instance.Info;
        public PlayableCharacter Character;
        public int prevSlots;
        public ItemObject[] backpackerBackup = new ItemObject[9], savedBackpackItems = new ItemObject[9];
        public Dictionary<TinkererScrapPart, int> partsInBackup = new(), savedParts = new();
        public string[] ach_triggers = new string[9];
        public bool diplomaWrenchBoosted = false;

        public override void Reset()
        {
            Character = PlayableCharsPlugin.Instance.extraSave.Item1;
            prevSlots = 5;
            backpackerBackup = new ItemObject[9];
            var nothing = ItemMetaStorage.Instance.FindByEnum(Items.None).value;
            for (int i = 0; i < backpackerBackup.Length; i++)
                backpackerBackup[i] = nothing;
            PlayableCharsPlugin.Instance.gameSave.partsInBackup = new();
            diplomaWrenchBoosted = false;
            AchievementTracker.Instance?.Reset();
        }

        public override void Save(BinaryWriter writer)
        {
            base.Save(writer);
            if (Chainloader.PluginInfos.ContainsKey("skid.librarylib"))
                AchievementTracker.Instance?.Save(writer);
        }

        public override void Load(BinaryReader reader)
        {
            base.Load(reader);
            if (Chainloader.PluginInfos.ContainsKey("skid.librarylib"))
                AchievementTracker.Instance?.Load(reader);

        }

        public override void OnCGMCreated(CoreGameManager instance, bool isFromSavedGame)
        {
            if (!isFromSavedGame)
            {
                CharacterSelector.Instance?.SetValues();
                AchievementTracker.Instance?.Reset();
            }
            else
            {
                backpackerBackup = savedBackpackItems.ToArray();
                partsInBackup = new(savedParts);
            }
            savedBackpackItems = new ItemObject[9];
            var nothing = ItemMetaStorage.Instance.FindByEnum(Items.None).value;
            for (int i = 0; i < savedBackpackItems.Length; i++)
                savedBackpackItems[i] = nothing;
            savedParts = new();
        }

        public override string[] GenerateTags()
        {
            var tags = new List<string>();
            if (Chainloader.PluginInfos.ContainsKey("skid.librarylib"))
                tags.Add("librarylib_achievementsmode");
            return tags.ToArray();
        }

        public override PlayableCharsGameJSON GetObjectToSave()
        {
            var data = new PlayableCharsGameJSON();
            data.character = new(Character);
            data.prevSlots = prevSlots;
            for (int i = 0; i < savedBackpackItems.Length; i++)
                data.backpackerBackup[i] = new(savedBackpackItems[i]);
            var allScraps = savedParts.ToList();
            data.scrappartsCount = new int[allScraps.Count];
            data.scrappartsBackup = new ScrapPartsIdentifier[allScraps.Count];
            for (int i = 0; i < allScraps.Count; i++)
            {
                data.scrappartsCount[i] = allScraps[i].Value;
                data.scrappartsBackup[i] = new(allScraps[i].Key);
            }
            data.diplomaWrenchBoosted = diplomaWrenchBoosted;

            return data;
        }

        public override void OnObjectLoaded(PlayableCharsGameJSON loadedObject)
        {
            Character = loadedObject.character.LocateObject();
            prevSlots = loadedObject.prevSlots;
            for (int i = 0; i < loadedObject.backpackerBackup.Length; ++i)
                savedBackpackItems[i] = loadedObject.backpackerBackup[i].LocateObject();
            savedParts = new();
            for (int i = 0; i < loadedObject.scrappartsBackup.Length; i++)
                savedParts.Add(loadedObject.scrappartsBackup[i].GetScrapPartObject(), loadedObject.scrappartsCount[i]);
            diplomaWrenchBoosted = loadedObject.diplomaWrenchBoosted;
        }

        public override string SaveText() => RijndaelEncryption.Encrypt(JsonUtility.ToJson(GetObjectToSave()), "PLAYABLECHARSGAME_" + PlayerFileManager.Instance.fileName);

        public override void LoadText(string toLoad) => OnObjectLoaded(JsonUtility.FromJson<PlayableCharsGameJSON>(RijndaelEncryption.Decrypt(toLoad, "PLAYABLECHARSGAME_" + PlayerFileManager.Instance.fileName)));

        /*public override string DisplayTags(string[] tags)
        {
            string with = "";
            if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.playablecharacters.modded"))
            {
                with = " w/ ";
                if (Chainloader.PluginInfos.ContainsKey("pixelguy.pixelmodding.baldiplus.bbextracontent"))
                    with += "Baldi's Basics Times" + (Chainloader.PluginInfos.ContainsKey("pixelguy.pixelmodding.baldiplus.bbextracontent") ? " & " : "");
                if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.bcarnellchars"))
                    with += "B. Carnell's Plus Pack";
            }
            return "Standard Mode" + with;
        }*/
    }

    [Serializable]
    internal class PlayableCharsGameJSON
    {
        public PlayableCharacterIdentifier character;
        public int prevSlots;
        public ModdedItemIdentifier[] backpackerBackup = new ModdedItemIdentifier[9];
        public int[] scrappartsCount = new int[0];
        public ScrapPartsIdentifier[] scrappartsBackup = new ScrapPartsIdentifier[0];
        public bool diplomaWrenchBoosted = false;
    }

    [Serializable]
    public struct PlayableCharacterIdentifier // THIS MISTAKE, THIS BIG MISTAKE MADE ME MESS UP VERY BAD!! SO I HAD TO CREATE THIS!
    {
        public byte version;

        public string PluginGUID;

        public string playablecharName;

        public void Write(BinaryWriter writer)
        {
            writer.Write(version);
            writer.Write(PluginGUID);
            writer.Write(playablecharName);
        }

        public PlayableCharacter LocateObject()
        {
            PlayableCharacterIdentifier thiz = this;
            PlayableCharacter[] array = PlayableCharacterMetaStorage.Instance.FindAll(x => x.value.info.Metadata.GUID == thiz.PluginGUID && x.value.name.ToLower().Replace(" ", "") == thiz.playablecharName.ToLower().Replace(" ", "")).ToValues();
            if (array.Length != 0) return array.Last();

            return null;
        }

        public PlayableCharacterIdentifier(PlayableCharacter objct)
        {
            PlayableCharacter chara = PlayableCharacterMetaStorage.Instance.Find(x => x.value == objct).value;
            if (chara == null) throw new NullReferenceException("Playable character: " + objct.name + " does not exist! Can't create PlayableCharacterIdentifier!");
            version = 0;
            PluginGUID = chara.info.Metadata.GUID;
            playablecharName = objct.name;
        }

        public static PlayableCharacterIdentifier Read(BinaryReader reader)
        {
            PlayableCharacterIdentifier result = default(PlayableCharacterIdentifier);
            result.version = reader.ReadByte();
            result.PluginGUID = reader.ReadString();
            result.playablecharName = reader.ReadString();
            return result;
        }
    }

    [Serializable]
    public struct ScrapPartsIdentifier
    {
        public byte version;

        public string PluginGUID;

        public string scrappartScriptableObjectName;

        public void Write(BinaryWriter writer)
        {
            writer.Write(version);
            writer.Write(PluginGUID);
            writer.Write(scrappartScriptableObjectName);
        }

        public TinkererScrapPart GetScrapPartObject()
        {
            string
                _guid = PluginGUID,
                _name = scrappartScriptableObjectName;
            return PlayableCharsPlugin.scrappartMetaStorage.Find(x => x.info.Metadata.GUID == _guid && x.value.name == _name).value;
        }

        public ScrapPartsIdentifier(TinkererScrapPart objct)
        {
            TinkererScrapPartMetaData meta = objct.GetMeta();
            if (meta == null) throw new NullReferenceException("Scrap part: " + objct.name + " doesn't have meta! Can't create " + nameof(ScrapPartsIdentifier) + "!");
            version = 0;
            PluginGUID = meta.info.Metadata.GUID;
            scrappartScriptableObjectName = objct.name;
        }

        public static ScrapPartsIdentifier Read(BinaryReader reader)
        {
            ScrapPartsIdentifier result = default;
            result.version = reader.ReadByte();
            result.PluginGUID = reader.ReadString();
            result.scrappartScriptableObjectName = reader.ReadString();
            return result;
        }
    }
}

[Serializable]
internal class PlayerFileData
{
    public int saveVersion;
    public AchievementData achievementData;
    public int gamesSinceError;
    public int errorCount;
    public bool classicWon;
    public bool partyWon;
    public bool demoWon;
    public bool glitchWon;
    public bool bossSeen;
    public bool[] flags = new bool[6];
    public bool reduceFlashing;
}

