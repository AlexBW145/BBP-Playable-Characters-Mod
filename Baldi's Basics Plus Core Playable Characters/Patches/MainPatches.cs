using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.PlusExtensions;
using MTM101BaldAPI.Registers;
using MTM101BaldAPI.SaveSystem;
using MTM101BaldAPI.UI;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BBP_Playables.Core.Patches
{
    [HarmonyPatch(typeof(MainMenu), "Start")]
    class PartygoerThinkerUnlock
    {
        static void Postfix(ref GameObject ___seedInput)
        {
            PlayableCharsPlugin.gameStarted = false;
            if (!PlayableCharacterMetaStorage.Instance.Find(x => x.value.name == "The Partygoer").value.unlocked && PlayerFileManager.Instance.clearedLevels[2])
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Partygoer");
            if (!PlayableCharacterMetaStorage.Instance.Find(x => x.value.name == "The Thinker").value.unlocked && PlayableCharacterMetaStorage.Instance.FindAll(x => x.value.unlocked && x.info == PlayableCharsPlugin.Instance.Info && (!x.flags.HasFlag(PlayableFlags.UnlockedFromStart) || x.value.name.ToLower().Replace(" ", "") == "cyln_loon")).ToValues().Count() >= 4)
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Thinker");
            if (!PlayableCharacterMetaStorage.Instance.Find(x => x.value.name == "The Backpacker").value.unlocked // FIND ALL except those item points and the map...
                //&& PlayerFileManager.Instance.foundItems.ToList().FindAll(x => x == true).Count >= 17
                && PlayableCharacterMetaStorage.Instance.Find(x => x.value.name == "The Thinker").value.unlocked)
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Backpacker");
            if (!ModdedFileManager.Instance.saveData.saveAvailable)
                PlayableCharsPlugin.Instance.gameSave.Reset();
            //Debug.Log(PlayerFileManager.Instance.foundItems.ToList().FindAll(x => x == true).Count + "\n" + PlayerFileManager.Instance.foundChars.ToList().FindAll(x => x == true).Count + "\n" + PlayerFileManager.Instance.foundEvnts.ToList().FindAll(x => x == true).Count);
            /*if (___seedInput != null && ___seedInput?.transform.parent.Find("MainNew") != null) {
                ___seedInput.transform.parent.Find("MainNew").GetComponent<StandardMenuButton>().transitionOnPress = true;
                ___seedInput.transform.parent.Find("MainNew").GetComponent<StandardMenuButton>().transitionType = UiTransition.SwipeRight;
                ___seedInput.transform.parent.Find("MainNew").GetComponent<StandardMenuButton>().transitionTime = 1.0666667f;
            }*/

            var thething = new GameObject("Portrait", typeof(Image), typeof(CharacterSelector)).GetComponent<Image>();
            CharacterSelector.Instance.portrait = thething;
            var text = GameObject.Instantiate(___seedInput.transform.parent.Find("PlayStyle").GetComponentInChildren<TextMeshProUGUI>(), thething.transform, false);
            text.rectTransform.anchoredPosition = Vector2.up * 80f;
            text.font = BaldiFonts.ComicSans18.FontAsset();
            text.fontSize = BaldiFonts.ComicSans18.FontSize();
            text.autoSizeTextContainer = true;
            GameObject.Destroy(text.GetComponent<TextLocalizer>());
            CharacterSelector.Instance.text = text;
            thething.sprite = PlayableCharsPlugin.assetMan.Get<Sprite>("Portrait/Fanon");
            thething.transform.SetParent(___seedInput.transform.parent, false);
            thething.rectTransform.anchorMin = new Vector2(1, 0);
            thething.rectTransform.anchorMax = new Vector2(1, 0);
            thething.rectTransform.pivot = new Vector2(1, 0);
            thething.rectTransform.anchoredPosition = new Vector2(-110f, 10f);
            var leftbutton = GameObject.Instantiate(___seedInput.transform.parent.Find("PlayStyle").GetChild(0), thething.transform, false);
            leftbutton.transform.localScale = Vector3.one;
            leftbutton.GetComponent<RectTransform>().anchoredPosition = Vector2.left * 50;
            var but = leftbutton.GetComponent<StandardMenuButton>();
            but.OnPress = new UnityEngine.Events.UnityEvent();
            but.OnPress.AddListener(() => CharacterSelector.Instance.ButtonPress(false));
            but.OnHighlight = new UnityEngine.Events.UnityEvent();
            var rightbutton = GameObject.Instantiate(___seedInput.transform.parent.Find("PlayStyle").GetChild(1), thething.transform, false);
            rightbutton.transform.localScale = Vector3.one;
            rightbutton.GetComponent<RectTransform>().anchoredPosition = Vector2.right * 50;
            but = rightbutton.GetComponent<StandardMenuButton>();
            but.OnPress = new UnityEngine.Events.UnityEvent();
            but.OnPress.AddListener(() => CharacterSelector.Instance.ButtonPress(true));
            but.OnHighlight = new UnityEngine.Events.UnityEvent();
            thething.transform.SetSiblingIndex(thething.transform.GetSiblingIndex() - 1);
            var tooltip = GameObject.Instantiate(___seedInput.transform.parent.Find("TooltipHotspots").GetChild(1), /*___seedInput.transform.parent.Find("TooltipHotspots")*/ thething.transform, false).GetComponent<StandardMenuButton>();
            var recttrans = tooltip.GetComponent<RectTransform>();
            recttrans.anchorMin = Vector2.one/2f;
            recttrans.anchorMax = Vector2.one/2f;
            recttrans.pivot = Vector2.one/2f;
            recttrans.anchoredPosition = text.rectTransform.anchoredPosition;
            recttrans.sizeDelta = new Vector2(130f, 32f);
            var controllert = ___seedInput.transform.parent.GetComponent<TooltipController>();
            tooltip.OnHighlight = new UnityEngine.Events.UnityEvent();
            tooltip.OnHighlight.AddListener(() => controllert.UpdateTooltip(CharacterSelector.Instance.GetDesc()));
            tooltip.OffHighlight = new UnityEngine.Events.UnityEvent();
            tooltip.OffHighlight.AddListener(controllert.CloseTooltip);
        }
    }

    [HarmonyPatch(typeof(BaldiDance), nameof(BaldiDance.CrashSound), [])]
    class WinGameBugfix
    {
        static void Prefix()
        {
            PlayableCharsPlugin.Instance.gameSave.Reset();
            PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Partygoer");
        }
    }

    /*[HarmonyPatch(typeof(StandardMenuButton))]
    class MenuButtonPatches
    {
        [HarmonyPatch(nameof(StandardMenuButton.Press)), HarmonyPrefix]
        static void Transit(StandardMenuButton __instance)
        {
            if (__instance.OnPress.m_PersistentCalls.GetListeners().ToList().Exists(x => x.methodName == nameof(GameLoader.Initialize)))
            {
                if (__instance.OnPress.m_PersistentCalls.GetListeners().ToList().Exists(x => x.target.name.ToLower() == "pickfieldtrip"))
                {
                    PlayableCharsGame.Character = PlayableCharacterMetaStorage.Instance.All().ToValues().First();
                    SceneManager.LoadSceneAsync("Game");
                    return;
                }
                __instance.transitionOnPress = true;
                __instance.transitionType = UiTransition.SwipeRight;
                __instance.transitionTime = 1.0666667f;
            }
        }
    }*/

    [HarmonyPatch(typeof(BaseGameManager), "LoadNextLevel")]
    class CertainUnlocks
    {
        internal static bool Testy = false;
        private static FieldInfo allBackupItems = AccessTools.DeclaredField(typeof(CoreGameManager), "backupItems");
        static void Prefix(BaseGameManager __instance, ref float ___time)
        {
            if (CoreGameManager.Instance.currentMode == Mode.Free || __instance.levelObject == null) return;
            if (Testy && __instance is MainGameManager)
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Test Subject");
            if ((CoreGameManager.Instance.GetPlayer(0).itm.items.ToList().FindAll(x => x.itemType == Items.ZestyBar).Count + CoreGameManager.Instance.currentLockerItems.ToList().FindAll(x => x.itemType == Items.ZestyBar).Count) >= 3
                && __instance.levelObject.finalLevel)
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Troublemaker");
            List<ItemObject[]> backup = (List<ItemObject[]>)allBackupItems.GetValue(CoreGameManager.Instance);
            float time = 49f + __instance.NotebookTotal + (Mathf.Max(__instance.Ec.levelSize.x, __instance.Ec.levelSize.z) - Mathf.Min(__instance.Ec.levelSize.x, __instance.Ec.levelSize.z));
#if DEBUG
            string text = Mathf.Floor(time % 60f).ToString();
            if (Mathf.Floor(time % 60f) < 10f)
            {
                text = "0" + Mathf.Floor(time % 60f);
            }

            PlayableCharsPlugin.Log.LogInfo("Required time: " + Mathf.Floor(time / 60f) + ":" + text);
#endif
            if (CoreGameManager.Instance.sceneObject.name == "MainLevel_1" && (float)___time < time && CoreGameManager.Instance.Lives == 2
                && PlayableCharsPlugin.Instance.Character.name.ToLower().Replace(" ", "") == "thedefault" && PlayableCharsPlugin.Instance.Character.info == PlayableCharsPlugin.Instance.Info
                && backup[0].ToList().TrueForAll(x => x == ItemMetaStorage.Instance.FindByEnum(Items.None).value)
                && __instance.FoundNotebooks == __instance.NotebookTotal)
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Speedrunner");
        }
    }

    [HarmonyPatch(typeof(BaseGameManager), nameof(BaseGameManager.BeginPlay))]
    class TestSubjectUnlockBugfix
    {
        static void Postfix(BaseGameManager __instance)
        {
            CertainUnlocks.Testy = __instance.Ec.npcsToSpawn.Exists(x => x.Character == Character.LookAt);
            //Debug.Log("Test Subject unlock method is " + CertainUnlocks.Testy);
        }
    }

    [HarmonyPatch(typeof(BaseGameManager), nameof(BaseGameManager.CollectNotebook))]
    class UnlockMagical
    {
        static void Postfix(BaseGameManager __instance)
        {
            if (__instance.NotebookTotal >= 9 && __instance.FoundNotebooks >= Mathf.CeilToInt((float)__instance.NotebookTotal / 2f)
                && __instance.levelObject?.timeOutEvent != null && CoreGameManager.Instance.sceneObject?.GetMeta()?.tags?.Contains("main") == true
                && !__instance.Ec.timeOut && (__instance.Ec.RemainingTime - 60) > 0)
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "Magical Student");
        }
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.Clicked))]
    class TinkerneerUnlock
    {
        static void Prefix(int player, Pickup __instance)
        {
            if (__instance.item == PlayableCharsPlugin.assetMan.Get<ItemObject>("TinkererUnlockItem") && CoreGameManager.Instance.GetPlayer(player).itm.InventoryFull())
            {
                void OnCollectDiploma(Pickup pickup, int _player)
                {
                    __instance.OnItemCollected -= OnCollectDiploma;
                    __instance.Hide(false);
                    __instance.AssignItem(PlayableCharsPlugin.assetMan.Get<ItemObject>("TinkerneerWrench"));
                    __instance.Collect(_player);
                }
                __instance.OnItemCollected += OnCollectDiploma;


            }
            if (CoreGameManager.Instance.currentMode == Mode.Main
                && CoreGameManager.Instance.GetPoints(player) >= __instance.price && !__instance.free && __instance.showDescription &&
                __instance.item == PlayableCharsPlugin.assetMan.Get<ItemObject>("TinkererUnlockItem"))
                PlayableCharsPlugin.UnlockCharacter(PlayableCharsPlugin.Instance.Info, "The Tinkerneer");
        }
    }

    /*[HarmonyPatch]
    class CharSelectScreenAdds
    {
        [HarmonyPatch(typeof(ElevatorScreen), "Initialize"), HarmonyPostfix]
        static void AddSelectScreen(ElevatorScreen __instance)
        {
            if (((PlayableCharsPlugin.Instance.Character == null && !ModdedFileManager.Instance.saveData.saveAvailable)
                || (!Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.endlessfloors") && !CoreGameManager.Instance.SaveEnabled && CoreGameManager.Instance.GetPlayer(0) == null))
                && UnityEngine.Object.FindObjectOfType<CharacterSelectScreen>(false) == null)
            {
                __instance.gameObject.SetActive(false);
                UnityEngine.Object.Instantiate(PlayableCharsPlugin.assetMan.Get<GameObject>("CharSelectScreen")).SetActive(true);
            }
        }
        [HarmonyPatch(typeof(GameLoader), "LoadReady"), HarmonyPrefix, HarmonyPriority(Priority.First)]
        static bool DisableSceneChange()
        {
            return !((PlayableCharsPlugin.Instance.Character == null && !ModdedFileManager.Instance.saveData.saveAvailable)
                || (!Chainloader.PluginInfos.ContainsKey("mtm101.rulerp.baldiplus.endlessfloors") && !CoreGameManager.Instance.SaveEnabled && CoreGameManager.Instance.GetPlayer(0) == null));
        }
    }*/

    [HarmonyPatch]
    class PlayerPatches
    {
        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.SpawnPlayers)), HarmonyTranspiler]
        static IEnumerable<CodeInstruction> ReplacePrefabs(IEnumerable<CodeInstruction> instructions)
        {
            var instructionsList = instructions.ToList();
            for (int i = 0; i < instructionsList.Count; i++)
            {
                if (i < instructionsList.Count - 2 && instructionsList[i + 1].opcode == OpCodes.Ldfld && instructionsList[i + 1].OperandIs(AccessTools.Field(typeof(CoreGameManager), nameof(CoreGameManager.playerPref))))
                    continue;
                else if (instructionsList[i].opcode == OpCodes.Ldfld && instructionsList[i].OperandIs(AccessTools.Field(typeof(CoreGameManager), nameof(CoreGameManager.playerPref))))
                {
                    yield return new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(PlayableCharsPlugin), nameof(PlayableCharsPlugin.Instance)));
                    yield return new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(PlayableCharsPlugin), nameof(PlayableCharsPlugin.Character)));
                    yield return new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(PlayableCharacter), nameof(PlayableCharacter.prefab)));
                }
                else
                    yield return instructionsList[i];
            }
            yield break;
        }

        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.SpawnPlayers)), HarmonyPrefix, HarmonyPriority(Priority.High)]
        static void InitPlayables(CoreGameManager __instance, ref HudManager ___hudPref, ref HudManager[] ___huds)
        {
            CustomLevelGenerationParameters lvl = BaseGameManager.Instance.levelObject as CustomLevelGenerationParameters;
            if (PlayableCharsPlugin.Instance.Character.componentType == typeof(PlayableRandomizer)
                || ((bool?)lvl?.GetCustomModValue(PlayableCharsPlugin.Instance.Info, "randomizeralways") == true && PlayableCharsPlugin.IsRandom))
                PlayableRandomizer.RandomizePlayable();
            /*if (CoreGameManager.Instance.GetPlayer(0) != null) // Was using this for reiniting the HUD on every next level, but whatever...
                CoreGameManager.Instance.ReflectionInvoke("DestroyPlayers", []);*/
            // Nothing good to do, this will possibly have multiplayer issues.
            //__instance.playerPref = PlayableCharsPlugin.Instance.Character.prefab; // If you are looking at this, I will move this to a transpiler if a Multiplayer mod exists. Most playables here uses the default prefab.
            for (int i = 0; i < __instance.setPlayers; i++)
                if (__instance.GetPlayer(i) != null)
                {
                    HudManager oldhud = CoreGameManager.Instance.GetHud(i);
                    ___huds[i] = GameObject.Instantiate(___hudPref);
                    ___huds[i].hudNum = i;
                    if (!PlayerFileManager.Instance.authenticMode)
                        ___huds[i].Canvas().worldCamera = CoreGameManager.Instance.GetCamera(i).canvasCam;
                    GameObject.Destroy(oldhud.gameObject);
                }
        }
        [HarmonyPatch(typeof(CoreGameManager),nameof(CoreGameManager.SpawnPlayers)), HarmonyPostfix]
        static void InitVars(CoreGameManager __instance) // Bugfix with Partygoer's Wrapping Bundles
        {
            for (int i = 0; i < __instance.setPlayers; i++)
            {
                var player = __instance.GetPlayer(i);
                player.gameObject.GetOrAddComponent<PlrPlayableCharacterVars>().Init(player);
            }
        }
        private static readonly ConstructorInfo labelConstructor = AccessTools.Constructor(typeof(Label), [typeof(int)], false);
        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.SpawnPlayers)), HarmonyTranspiler, HarmonyPriority(Priority.High)] // The hotfix with item backups took me almost a day and I hate how item backups are called in.
        private static IEnumerable<CodeInstruction> PatchPlayers(IEnumerable<CodeInstruction> instructions)
        {
            CodeInstruction[] instructionsInsertBase = [
                new CodeInstruction(OpCodes.Ldarg_0),
                CodeInstruction.LoadField(typeof(CoreGameManager), "players"),
                new CodeInstruction(OpCodes.Ldloc_1),
                new CodeInstruction(OpCodes.Ldelem_Ref),
                new CodeInstruction(OpCodes.Ldarg_0),
                Transpilers.EmitDelegate(PatchEmStats)
                ],
                instructionInsertBackup = [
                    new CodeInstruction(OpCodes.Ldloc_2),
                    new CodeInstruction(OpCodes.Ldarg_0),
                    CodeInstruction.LoadField(typeof(CoreGameManager), "players"),
                    new CodeInstruction(OpCodes.Ldloc_1),
                    new CodeInstruction(OpCodes.Ldelem_Ref),
                    Transpilers.EmitDelegate(RestoreActualVars)
                    ];
            return new CodeMatcher(instructions)
            /*.End().MatchBack(false,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(CodeInstruction.LoadField(typeof(CoreGameManager), "restoreItemsOnSpawn")),
            new CodeMatch(x => x.Branches(out Label? label) && label.HasValue))*/
            .Start().MatchForward(true,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(CodeInstruction.LoadField(typeof(CoreGameManager), "players")),
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(OpCodes.Ldelem_Ref),
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(CodeInstruction.StoreField(typeof(PlayerManager), nameof(PlayerManager.playerNumber))))
            .ThrowIfInvalid($"Failed to patch {nameof(CoreGameManager.SpawnPlayers)}!")
            .Advance(1).InsertAndAdvance(instructionsInsertBase)
            .MatchForward(true,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(CodeInstruction.LoadField(typeof(CoreGameManager), "players")),
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(OpCodes.Ldelem_Ref),
            new CodeMatch(CodeInstruction.LoadField(typeof(PlayerManager), nameof(PlayerManager.itm))),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(ItemManager), nameof(ItemManager.UpdateTargetInventorySize))))
            .ThrowIfInvalid($"Failed to patch {nameof(CoreGameManager.SpawnPlayers)}!")
            .Advance(1).InsertAndAdvance(instructionsInsertBase).InsertAndAdvance(instructionInsertBackup)
            .MatchForward(true,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(CodeInstruction.LoadField(typeof(CoreGameManager), "players")),
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(OpCodes.Ldelem_Ref),
            new CodeMatch(CodeInstruction.LoadField(typeof(PlayerManager), nameof(PlayerManager.itm))),
            new CodeMatch(OpCodes.Ldloc_2),
            new CodeMatch(CodeInstruction.LoadField(typeof(PlayerManager), nameof(PlayerManager.itm))),
            new CodeMatch(CodeInstruction.LoadField(typeof(ItemManager), nameof(ItemManager.items))),
            new CodeMatch(CodeInstruction.StoreField(typeof(ItemManager), nameof(ItemManager.items))))
            .ThrowIfInvalid($"Failed to patch {nameof(CoreGameManager.SpawnPlayers)}!")
            .Advance(1).InsertAndAdvance(instructionsInsertBase).InsertAndAdvance(instructionInsertBackup)
            .InstructionEnumeration();
        }
        private static void RestoreActualVars(PlayerManager prevLevelPlayer, PlayerManager instance)
        {
            if (prevLevelPlayer.GetComponent<BackpackerBackpack>() != null && instance.GetComponent<BackpackerBackpack>() != null)
            {
                var items = instance.GetComponent<BackpackerBackpack>().items;
                var prevItems = prevLevelPlayer.GetComponent<BackpackerBackpack>().items;
                for (int i = 0; i < prevItems.Length; i++)
                    items[i] = prevItems[i];
                instance.GetComponent<BackpackerBackpack>().items = items;
            }
            if (prevLevelPlayer.GetComponent<TinkererManagerComponent>() != null && instance.GetComponent<TinkererManagerComponent>() != null)
                instance.GetComponent<TinkererManagerComponent>().partsInInv = new(prevLevelPlayer.GetComponent<TinkererManagerComponent>().partsInInv);
        }
        private static void PatchEmStats(PlayerManager instance, CoreGameManager __instance)
        {
            instance.gameObject.GetOrAddComponent<PlrPlayableCharacterVars>().Init(instance);
            var originalStats = PlayableCharacterMetaStorage.Instance.Find(x => x.nameLocalizationKey == "The Default" && x.info == PlayableCharsPlugin.Instance.Info).value; // Issue: In game managers that changes player's stats, it will be overwritten by this patch.
            bool[] originalStatsAttained = {
                    instance.plm.walkSpeed == originalStats.walkSpeed,
                    instance.plm.runSpeed == originalStats.runSpeed,
                    instance.plm.staminaDrop == originalStats.staminaDrop,
                    instance.plm.staminaRise == originalStats.staminaRise,
                    instance.plm.staminaMax == originalStats.staminaMax
                };
            if (instance.GetMovementStatModifier() != null)
            {
                var statmodifier = instance.GetMovementStatModifier();
                if (originalStatsAttained[0])
                    statmodifier.ChangeBaseStat("walkSpeed", PlayableCharsPlugin.Instance.Character.walkSpeed);
                if (originalStatsAttained[1])
                    statmodifier.ChangeBaseStat("runSpeed", PlayableCharsPlugin.Instance.Character.runSpeed);
                if (originalStatsAttained[2])
                    statmodifier.ChangeBaseStat("staminaDrop", PlayableCharsPlugin.Instance.Character.staminaDrop);
                if (originalStatsAttained[3])
                    statmodifier.ChangeBaseStat("staminaRise", PlayableCharsPlugin.Instance.Character.staminaRise);
                if (originalStatsAttained[4])
                    statmodifier.ChangeBaseStat("staminaMax", PlayableCharsPlugin.Instance.Character.staminaMax);
            }
            if (originalStatsAttained[0])
                instance.plm.walkSpeed = PlayableCharsPlugin.Instance.Character.walkSpeed;
            if (originalStatsAttained[1])
                instance.plm.runSpeed = PlayableCharsPlugin.Instance.Character.runSpeed;
            if (originalStatsAttained[2])
                instance.plm.staminaDrop = PlayableCharsPlugin.Instance.Character.staminaDrop;
            if (originalStatsAttained[3])
                instance.plm.staminaRise = PlayableCharsPlugin.Instance.Character.staminaRise;
            if (originalStatsAttained[4])
                instance.plm.staminaMax = PlayableCharsPlugin.Instance.Character.staminaMax;
            __instance.GetHud(instance.playerNumber).transform.Find("Staminometer").gameObject.SetActive(PlayableCharsPlugin.Instance.Character.staminaMax > 0f);
            instance.plm.stamina = PlayableCharsPlugin.Instance.Character.staminaMax;
            instance.gameObject.AddComponent(PlayableCharsPlugin.Instance.Character.componentType);
            bool endless = false;
#if false
            if (Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.arcadeendlessforever"))
                endless = Chainloader.PluginInfos.ContainsKey("alexbw145.baldiplus.arcadeendlessforever") && EndlessFloorsFuncs.Is99();
#endif
            if (!endless)
            {
                if (!PlayableCharsPlugin.gameStarted)
                    instance.itm.defaultInventorySize = PlayableCharsPlugin.Instance.Character.slots;
                else
                    instance.itm.defaultInventorySize = PlayableCharsPlugin.Instance.gameSave.prevSlots;
                instance.itm.UpdateTargetInventorySize();
                PlayableCharsPlugin.Instance.gameSave.prevSlots = instance.itm.defaultInventorySize;
                if (!PlayableCharsPlugin.gameStarted)
                    for (int i = 0; i < PlayableCharsPlugin.Instance.Character.startingItems.Length; i++)
                        instance.itm.SetItem(PlayableCharsPlugin.Instance.Character.startingItems[i], i);
            }
            instance.gameObject.GetComponent<PlayableCharacterComponent>()?.Initialize();
            switch (PlayableCharsPlugin.Instance.Character.name.ToLower().Replace(" ", ""))
            {
                default:
                    if (!endless)
                        PlayableCharsPlugin.Instance.Character.OnInitAction?.Invoke(instance, false);
                    break;
                case "thetinkerneer" or "magicalstudent":
                    instance.itm.LockSlot(0, true);
                    break;
            }
            if (!PlayableCharsPlugin.gameStarted)
                instance.itm.selectedItem = 0;
            PlayableCharsPlugin.gameStarted = true;
            instance.itm.UpdateItems();
            if (PlayableCharsPlugin.Instance.Character.name.ToLower().Replace(" ", "") != "thebackpacker" && PlayableCharsPlugin.Instance.gameSave.backpackerBackup.Any(x => x.itemType != Items.None))
                for (int i = 0; i < PlayableCharsPlugin.Instance.gameSave.backpackerBackup.Length; i++)
                    PlayableCharsPlugin.Instance.gameSave.backpackerBackup[i] = ItemMetaStorage.Instance.FindByEnum(Items.None).value;
            if (PlayableCharsPlugin.Instance.gameSave.diplomaWrenchBoosted && instance.gameObject.GetComponent<TinkererManagerComponent>() == null)
                instance.gameObject.AddComponent<TinkererManagerComponent>().Initialize();
        }

        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.Save)), HarmonyPriority(Priority.First), HarmonyPrefix]
        static void SaveBackupBackpack(CoreGameManager __instance)
        {
            if (__instance.GetPlayer(0).gameObject.GetComponent<BackpackerBackpack>() != null)
            {
                var items = __instance.GetPlayer(0).gameObject.GetComponent<BackpackerBackpack>().items;
                for (int i = 0; i < items.Length; i++)
                    PlayableCharsPlugin.Instance.gameSave.savedBackpackItems[i] = items[i];
            }
            if (__instance.GetPlayer(0).gameObject.GetComponent<TinkererManagerComponent>() != null)
                PlayableCharsPlugin.Instance.gameSave.savedParts = new(__instance.GetPlayer(0).gameObject.GetComponent<TinkererManagerComponent>().partsInInv);
        }
        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.BackupPlayers)), HarmonyPriority(Priority.First), HarmonyPostfix]
        static void BackupBackupBackpack(CoreGameManager __instance) // Took me long enough to bugfix a common mistake.
        {
            if (__instance.GetPlayer(0).gameObject.GetComponent<BackpackerBackpack>() != null)
            {
                var items = __instance.GetPlayer(0).gameObject.GetComponent<BackpackerBackpack>().items;
                for (int i = 0; i < PlayableCharsPlugin.Instance.gameSave.backpackerBackup.Length; i++)
                    PlayableCharsPlugin.Instance.gameSave.backpackerBackup[i] = items[i];
            }
            if (__instance.GetPlayer(0).gameObject.GetComponent<TinkererManagerComponent>() != null)
                PlayableCharsPlugin.Instance.gameSave.partsInBackup = new(__instance.GetPlayer(0).gameObject.GetComponent<TinkererManagerComponent>().partsInInv);
        }

        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.RestorePlayers)), HarmonyPriority(Priority.First), HarmonyPostfix]
        private static void RestoreBackups(CoreGameManager __instance)
        {
            __instance.GetPlayer(0).GetComponent<BackpackerBackpack>()?.RestoreItems();
            __instance.GetPlayer(0).GetComponent<TinkererManagerComponent>()?.RestoreScrapParts();
        }

        [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.RemoveItem)), HarmonyPriority(Priority.HigherThanNormal), HarmonyPrefix] // I don't like you.
        static bool PreventStealing(int val, ItemManager __instance, ref bool[] ___slotLocked)
        {
            if (__instance.items[val].GetMeta().tags.Contains("CharacterItemImportant")
                && __instance.items.Count(x => !x.GetMeta().tags.Contains("CharacterItemImportant")) > 0
                && ___slotLocked[val])
                __instance.RemoveRandomItem();
            return !(__instance.items[val].GetMeta().tags.Contains("CharacterItemImportant") && ___slotLocked[val]);
        }

        [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.AddItem), [typeof(ItemObject)]), HarmonyPriority(Priority.High), HarmonyPrefix] // I hate you.
        static bool PreventSwapWithLocked(ItemObject item, ItemManager __instance, ref bool[] ___slotLocked)
        {
            int num = 0;
            bool flag = false;
            for (int i = 0; i <= __instance.maxItem; i++)
            {
                if (__instance.items[i].itemType == Items.None)
                {
                    flag = true;
                    break;
                }
            }

            if (!flag && __instance.items[__instance.selectedItem].GetMeta().tags.Contains("CharacterItemImportant") && ___slotLocked[__instance.selectedItem])
            {
                while (___slotLocked[num] && num <= __instance.maxItem)
                    num = __instance.items.ToList().FindIndex(num, x => !x.GetMeta().tags.Contains("CharacterItemImportant"));
                __instance.items[num] = item;
                CoreGameManager.Instance.GetHud(__instance.pm.playerNumber).UpdateItemIcon(num, __instance.items[num].itemSpriteSmall);
                CoreGameManager.Instance.GetHud(__instance.pm.playerNumber).inventory.CollectItem(num, item);
                __instance.UpdateSelect();
                return false;
            }
            return true;
        }

        // I removed a backpacker patch because of the override variable that I didn't see.

        [HarmonyPatch(typeof(Bully), nameof(Bully.Initialize)), HarmonyPostfix]
        static void ItemNoLongerBeStolen(ref List<Items> ___itemsToReject)
        {
            foreach (var item in ItemMetaStorage.Instance.FindAllWithTags(false, "CharacterItemImportant").SelectMany(x => x.itemObjects))
                if (!___itemsToReject.Contains(item.itemType)) ___itemsToReject.Add(item.itemType);
        }

        // Useless, but it'll stay because of the Hide and Seek save system...
        [HarmonyPatch(typeof(CoreGameManager), nameof(CoreGameManager.RestorePlayers)), HarmonyPrefix]
        static bool ManagerCrashBugfix(CoreGameManager __instance, ref PlayerManager[] ___players, ref List<ItemObject[]> ___backupItems, ref ItemObject[] ___backupLockerItems)
        {
            PlayableCharsPlugin.gameStarted = true;
            return true;
        }

        [HarmonyPatch(typeof(Pickup), nameof(Pickup.Clicked)), HarmonyPrefix, HarmonyPriority(Priority.HigherThanNormal)]
        static bool DoNotPutImportantToLockers(int player, Pickup __instance)
        {
            // If the item is important to the character? (Given at the start of the game and the slot of it is locked...)
            bool[] slotlocked = (bool[])AccessTools.DeclaredField(typeof(ItemManager), "slotLocked").GetValue(CoreGameManager.Instance.GetPlayer(player).itm);
            bool isStorageLocker = (__instance.transform.GetComponentInParent<StorageLocker>() != null
                && CoreGameManager.Instance.GetPlayer(player).itm.items[CoreGameManager.Instance.GetPlayer(player).itm.selectedItem].GetMeta().tags.Contains("CharacterItemImportant")
                && slotlocked[CoreGameManager.Instance.GetPlayer(player).itm.selectedItem] == true);
            if (isStorageLocker)
                CoreGameManager.Instance.audMan.PlaySingle(Resources.FindObjectsOfTypeAll<SoundObject>().ToList().Find(x => x.name == "ErrorMaybe"));
            return !isStorageLocker;
        }

        [HarmonyPatch(typeof(StickerManager), nameof(StickerManager.GiveRandomStickers)), HarmonyPrefix]
        private static void FilterOutPlayableStickers(ref WeightedSticker[] potentialStickers) => potentialStickers = ExcludeStickersThatAreNotForThatPlayable(potentialStickers).ToArray<WeightedSticker>();
        [HarmonyPatch(typeof(WeightedListExtenstions), nameof(WeightedListExtenstions.RandomSelection), [typeof(List<WeightedSticker>)]), HarmonyPrefix]
        private static void FilterOutPlayableStickers(ref List<WeightedSticker> weightedStickers) => weightedStickers = ExcludeStickersThatAreNotForThatPlayable(weightedStickers).ToList<WeightedSticker>();
        [HarmonyPatch(typeof(WeightedSelection<Sticker>), nameof(WeightedSelection<Sticker>.ControlledRandomSelection))]
        [HarmonyPatch(typeof(WeightedSelection<Sticker>), nameof(WeightedSelection<Sticker>.ControlledRandomIndex))]
        [HarmonyPatch(typeof(WeightedSelection<Sticker>), nameof(WeightedSelection<Sticker>.RandomSelection))]
        [HarmonyPrefix]
        private static void FilterOutPlayableStickers(ref WeightedSelection<Sticker>[] items) => items = ExcludeStickersThatAreNotForThatPlayable(items.Cast<WeightedSticker>()).ToArray<WeightedSelection<Sticker>>();
        [HarmonyPatch(typeof(WeightedSelection<Sticker>), nameof(WeightedSelection<Sticker>.RandomIndexList))]
        [HarmonyPatch(typeof(WeightedSelection<Sticker>), nameof(WeightedSelection<Sticker>.ControlledRandomIndexList))]
        [HarmonyPatch(typeof(WeightedSelection<Sticker>), nameof(WeightedSelection<Sticker>.ControlledRandomSelectionList))]
        [HarmonyPrefix]
        private static void FilterOutPlayableStickers(ref List<WeightedSelection<Sticker>> items) => items = ExcludeStickersThatAreNotForThatPlayable(items.Cast<WeightedSticker>()).ToList<WeightedSelection<Sticker>>();

        static IEnumerable<WeightedSticker> ExcludeStickersThatAreNotForThatPlayable(IEnumerable<WeightedSticker> potentialStickers)
        {
            var metaStorage = StickerMetaStorage.Instance;
            List<WeightedSticker> dupe = [.. potentialStickers];
            potentialStickers.DoIf(sticker => metaStorage.Get(sticker.selection).value is PlayableCharacterStickerData, sticker =>
            {
                var playablecharsSticker = metaStorage.Get(sticker.selection).value;
                if (!playablecharsSticker.CanBeApplied())
                    dupe.Remove(sticker);
            });
            return dupe.AsEnumerable();
        }

        [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.UpdateTargetInventorySize)), HarmonyPostfix]
        static void BackpackerBackpackBugfix(ItemManager __instance) // Happens with inventory increase stickers
        {
            var backpack = __instance.gameObject.GetComponent<BackpackerBackpack>();
            ItemObject closedBackpack = PlayableCharsPlugin.assetMan.Get<ItemObject>("BackpackClosed"),
                openedBackpack = PlayableCharsPlugin.assetMan.Get<ItemObject>("BackpackOpen");
            if (backpack != null
                && (__instance.items.Contains(closedBackpack) || __instance.items.Contains(openedBackpack))
                && __instance.items[__instance.maxItem].itemType != closedBackpack.itemType)
            { // Backpacker got some issues while having duplicate backpacks.
                __instance.LockSlot(__instance.items.ToList().FindIndex(x => x.itemType == closedBackpack.itemType), false);
                __instance.SetItem(__instance.nothing, __instance.items.ToList().FindIndex(x => x?.itemType == closedBackpack.itemType));
                __instance.SetItem(closedBackpack, __instance.maxItem);
                __instance.LockSlot(__instance.maxItem, true);
                backpack.items[backpack.items.ToList().FindIndex(x => x?.itemType == openedBackpack.itemType)] = __instance.nothing;
                backpack.items[__instance.maxItem] = openedBackpack;
                __instance.UpdateItems();
            }
        }
    }
}
