using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public class GameLevelScene : Scene
    {
        private enum EndingType
        {
            None,
            NoMansLand,
            Overload,
            Escape,
            TrueEnding
        }

        private const int TotalHumanNPCs = 2;
        private const int InitialGhostPopulation = 2;
        private const int GhostOverloadThreshold = 114;

        // Order: left, right, up, down.
        private static readonly int[,] ScreenNeighbors =
        {
            // 0: River (level0)
            { 6, -1, -1, 3 },
            // 1: Player spawn (level1)
            { -1, -1, -1, 4 },
            // 2: N2 map, not placed on the supplied map yet
            { -1, -1, -1, -1 },
            // 3: River (level3)
            { 7, 4, 0, 9 },
            // 4: Host
            { 3, -1, 1, 10 },
            // 5: Square
            { -1, 13, -1, 11 },
            // 6: Edge (upper)
            { -1, 0, -1, 7 },
            // 7: Edge (middle)
            { -1, 3, 6, 8 },
            // 8: Edge (lower)
            { -1, 9, 7, -1 },
            // 9: River (lower)
            { 8, 10, 3, -1 },
            // 10: Street
            { 9, 11, 4, -1 },
            // 11: Street 2
            { 10, 12, 5, -1 },
            // 12: Temple
            { 11, -1, 13, -1 },
            // 13: Priest's house
            { 5, -1, -1, 12 }
        };

        private static readonly string[] ScreenFiles =
        {
            "level0.txt", "level1.txt", "level2.txt", "level3.txt",
            "level4.txt", "level5.txt", "edge_upper.txt", "edge_middle.txt",
            "edge_lower.txt", "river_lower.txt", "street.txt", "street2.txt",
            "temple.txt", "priest_house.txt"
        };

        private Player player;
        private int currentOverworldScreen = 1;
        private double elapsedGameSeconds;
        private const double DayDurationSeconds = 24 * 60;
        private readonly Dictionary<int, List<NPCSnapshot>> npcSnapshotsByScreen = new();
        private readonly Dictionary<int, List<SavedNPCCount>> npcCountsByScreen = new();
        private readonly HashSet<int> initializedScreens = new();
        private readonly Dictionary<int, List<GhostSplitRequest>> pendingGhostSplitsByScreen = new();
        private bool restoreNPCsFromSnapshot;
        private bool hasActiveOverworldScreen;
        private int activeOverworldScreen;
        private bool n5RelocationApplied;
        private int humanDeaths;
        private int ghostPopulation = InitialGhostPopulation;
        private bool hasWeapon;
        private EndingType ending;
        private readonly LoopProgressData loopProgress = SaveSystem.LoadLoopProgress();
        private HashSet<string> completedEndings => loopProgress.CompletedEndings;
        private int loopStartSanity = 100;
        private bool awaitingEdgeChoice;
        private int pendingEdgeTargetScreen = -1;
        private Vector2 pendingEdgeSpawn;
        private Vector2 pendingEdgeTransitionDirection;
        private bool isSaveLoadMenuOpen;
        private int selectedSaveLoadOption;
        private string saveLoadMessage = "";
        private static readonly string[] PauseOptions =
        {
            "RESUME", "SAVE GAME", "LOAD GAME", "TITLE MENU", "QUIT GAME"
        };
        private static readonly string[] EndingOptions = { "RESTART", "TITLE MENU" };
        private int selectedEndingOption;
        public bool IsSaveLoadMenuOpen => isSaveLoadMenuOpen;
        private bool isUnderground;
        private bool hasCaveEntrance;
        private bool hasCaveExit;
        private Vector2 caveEntrancePosition;
        private Vector2 caveExitPosition;
        private Action pendingScreenTransition;
        private RenderTarget2D outgoingScreen;
        private RenderTarget2D incomingScreen;
        private Vector2 screenTransitionDirection;
        private float screenTransitionTimer;
        private bool transitionFramesPrepared;
        private const float ScreenTransitionDuration = 0.35f;
        private bool IsScreenTransitioning => pendingScreenTransition != null;
        public bool IsGameOver => player != null &&
            (ending != EndingType.None || player.Sanity <= 0 || elapsedGameSeconds >= DayDurationSeconds);
        public override void Initialize(GraphicsDevice graphicsDevice)
        {
            base.Initialize(graphicsDevice);
            Services.GameLevelScene = this;
            outgoingScreen = new RenderTarget2D(
                graphicsDevice, Grid.PixelWidth, Grid.PixelHeight);
            incomingScreen = new RenderTarget2D(
                graphicsDevice, Grid.PixelWidth, Grid.PixelHeight);
            RegisterSpawner('P', pos =>
            {
                if (player == null)
                {
                    player = new Player(pos);
                }
                else
                {
                    player.Position = pos;
                }
                return player;
            });
            RegisterSpawner('1', pos => restoreNPCsFromSnapshot ? null : new GhostNPC(pos, "N1", "N1"));
            RegisterSpawner('2', pos => restoreNPCsFromSnapshot ? null : new GhostNPC(pos, "N2", "N2"));
            RegisterSpawner('3', pos => restoreNPCsFromSnapshot ? null : new GhostNPC(pos, "N3", "N3"));
            RegisterSpawner('4', pos => restoreNPCsFromSnapshot ? null : new HumanNPC(pos, "N4", "N4"));
            RegisterSpawner('5', SpawnN5);
            RegisterSpawner('W', pos => currentOverworldScreen == 12 &&
                !hasWeapon ? new WeaponPickup(pos) : null);
            RegisterSpawner('D', pos => new Corpse(pos));
            RegisterSpawner('C', pos =>
            {
                caveEntrancePosition = pos;
                hasCaveEntrance = true;
                return null;
            });
            RegisterSpawner('X', pos =>
            {
                caveExitPosition = pos;
                hasCaveExit = true;
                return null;
            });

            loopStartSanity = Math.Clamp(loopProgress.CurrentSanity, 1, 100);
            LoadScreen("level1.txt");
            player.SetSanity(loopStartSanity);
            RefreshTrueEndingUnlock();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsGameOver)
            {
                UpdateEndingScreen();
                return;
            }

            if (ProcessPendingEdgeChoice())
                return;

            ApplyN5RelocationIfNeeded();

            if (isSaveLoadMenuOpen)
            {
                UpdateSaveLoadMenu();
                return;
            }

            if (Input.IsKeyPressed(InputEvent.Escape) || Input.IsKeyPressed(InputEvent.Tab))
            {
                isSaveLoadMenuOpen = true;
                selectedSaveLoadOption = 0;
                saveLoadMessage = "";
                return;
            }

            if (IsScreenTransitioning)
            {
                UpdateScreenTransition(gameTime);
                return;
            }

            base.Update(gameTime);
            if (Services.DialogueSystem?.HasFlag("true_ending_revealed") == true)
                TriggerEnding(EndingType.TrueEnding);
            if (IsGameOver) return;

            if (player == null) return;

            if (!isUnderground && TryTriggerEdgeMidpointWarning())
                return;

            if (isUnderground && hasCaveExit && IsPlayerAt(caveExitPosition))
            {
                isUnderground = false;
                LoadScreen(GetScreenFileName(currentOverworldScreen),
                    caveEntrancePosition + new Vector2(0, Grid.TileSize));
                return;
            }

            if (!isUnderground && currentOverworldScreen == 4 &&
                hasCaveEntrance && IsPlayerAt(caveEntrancePosition))
            {
                isUnderground = true;
                LoadScreen("underground.txt");
                return;
            }

            if (!isUnderground)
            {
                TryTransitionAtScreenEdge();
            }
        }

        public void UpdateWorldClock(GameTime gameTime)
        {
            if (player == null || IsGameOver || isSaveLoadMenuOpen ||
                Services.DialogueSystem?.IsOpen == true)
                return;

            elapsedGameSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            int sanityLoss = (int)Math.Floor(
                elapsedGameSeconds / DayDurationSeconds * 100.0);
            int sanity = loopStartSanity - sanityLoss;
            player.SetSanity(sanity);
        }

        public void DrawStatus(SpriteBatch spriteBatch)
        {
            AssetManager assets = AssetManager.Instance;
            SpriteFont font = assets.GetFont();
            if (font == null || player == null)
                return;

            Color textLight = new Color(224, 248, 207);
            Color textMuted = new Color(134, 192, 108);
            Color missionColor = new Color(240, 232, 148);

            int elapsedGameMinutes = (int)Math.Floor(elapsedGameSeconds % DayDurationSeconds);
            int remainingMinutes = Math.Max(0, (int)DayDurationSeconds - elapsedGameMinutes);
            int remainingHours = remainingMinutes / 60;
            int remainingMinutesInHour = remainingMinutes % 60;

            string timeSanText = $"TIME: {remainingHours:D2}h{remainingMinutesInHour:D2}min  |  SAN: {player.Sanity,3}%";
            string mission = Services.DialogueSystem?.CurrentMission;
            string missionText = !string.IsNullOrWhiteSpace(mission) ? $"MISSION: {mission}" : "";

            const int padding = 10;
            const int sanBarWidth = 88;
            const int sanBarHeight = 10;
            Vector2 line1Size = font.MeasureString(timeSanText);
            Vector2 line2Size = string.IsNullOrEmpty(missionText) ? Vector2.Zero : font.MeasureString(missionText);

            int topPanelWidth = Math.Max((int)line1Size.X + sanBarWidth + 14, (int)line2Size.X) + padding * 2;
            int topPanelHeight = (int)line1Size.Y + (string.IsNullOrEmpty(missionText) ? 0 : (int)line2Size.Y + 6) + padding * 2;
            Rectangle topPanel = new Rectangle(14, 12, topPanelWidth, topPanelHeight);
            assets.DrawRetroPanel(spriteBatch, topPanel, 0.90f);

            AssetManager.DrawShadowedString(spriteBatch, font, timeSanText,
                new Vector2(topPanel.X + padding, topPanel.Y + padding), textLight);

            Rectangle sanBarBg = new Rectangle(
                topPanel.X + padding + (int)line1Size.X + 10,
                topPanel.Y + padding + ((int)line1Size.Y - sanBarHeight) / 2,
                sanBarWidth,
                sanBarHeight);
            assets.DrawRectangle(spriteBatch, sanBarBg, new Color(18, 42, 46));
            int filledWidth = (int)Math.Round(sanBarWidth * (player.Sanity / 100f));
            Color sanColor = player.Sanity > 50
                ? textMuted
                : player.Sanity > 25
                    ? new Color(230, 185, 90)
                    : new Color(220, 95, 85);
            if (filledWidth > 0)
            {
                assets.DrawRectangle(spriteBatch,
                    new Rectangle(sanBarBg.X, sanBarBg.Y, filledWidth, sanBarBg.Height), sanColor);
            }
            assets.DrawHollowRectangle(spriteBatch, sanBarBg, textLight, 1);

            if (!string.IsNullOrEmpty(missionText))
            {
                AssetManager.DrawShadowedString(spriteBatch, font, missionText,
                    new Vector2(topPanel.X + padding, topPanel.Y + padding + (int)line1Size.Y + 6),
                    missionColor);
            }

            string badgeText = hasWeapon ? "WEAPON: Armed  |  [ESC] Menu" : "WEAPON: None  |  [ESC] Menu";
            Vector2 badgeSize = font.MeasureString(badgeText);
            Rectangle rightPanel = new Rectangle(
                Game1.ScreenSize.X - (int)badgeSize.X - padding * 2 - 14,
                12,
                (int)badgeSize.X + padding * 2,
                (int)badgeSize.Y + padding * 2);
            assets.DrawRetroPanel(spriteBatch, rightPanel, 0.90f);
            AssetManager.DrawShadowedString(spriteBatch, font, badgeText,
                new Vector2(rightPanel.X + padding, rightPanel.Y + padding),
                hasWeapon ? textLight : textMuted);

            bool hideHints = Services.DialogueSystem?.IsOpen == true || isSaveLoadMenuOpen;
            if (!hideHints)
            {
                string prompt = IsWeaponNearby(player)
                    ? "SPACE - Pick up weapon"
                    : "SPACE - Talk / inspect";
                string killPrompt = hasWeapon ? "K - Kill character" : "K - Kill (need weapon)";
                Vector2 p1Size = font.MeasureString(prompt);
                Vector2 p2Size = font.MeasureString(killPrompt);
                int hintWidth = Math.Max((int)p1Size.X, (int)p2Size.X) + padding * 2;
                int hintHeight = (int)p1Size.Y + (int)p2Size.Y + 4 + padding * 2;
                Rectangle hintPanel = new Rectangle(14, Game1.ScreenSize.Y - hintHeight - 14, hintWidth, hintHeight);

                assets.DrawRetroPanel(spriteBatch, hintPanel, 0.90f);
                AssetManager.DrawShadowedString(spriteBatch, font, prompt,
                    new Vector2(hintPanel.X + padding, hintPanel.Y + padding), textLight);
                AssetManager.DrawShadowedString(spriteBatch, font, killPrompt,
                    new Vector2(hintPanel.X + padding, hintPanel.Y + padding + (int)p1Size.Y + 4),
                    hasWeapon ? textLight : textMuted);
            }

            if (isSaveLoadMenuOpen)
                DrawSaveLoadMenu(spriteBatch, font);
        }

        public void StartNewGameFromTitle()
        {
            RestartGame();
            isSaveLoadMenuOpen = false;
            saveLoadMessage = "";
        }

        public bool TryLoadFromTitle(out string message)
        {
            bool loaded = LoadSavedGame();
            message = saveLoadMessage;
            return loaded;
        }

        private void UpdateSaveLoadMenu()
        {
            if (Input.IsKeyPressed(InputEvent.Escape) || Input.IsKeyPressed(InputEvent.Tab))
            {
                isSaveLoadMenuOpen = false;
                return;
            }

            if (Input.IsKeyPressed(InputEvent.Up))
                selectedSaveLoadOption = (selectedSaveLoadOption + PauseOptions.Length - 1) % PauseOptions.Length;
            else if (Input.IsKeyPressed(InputEvent.Down))
                selectedSaveLoadOption = (selectedSaveLoadOption + 1) % PauseOptions.Length;

            Rectangle panel = GetPausePanelRect();
            Point mousePoint = new Point((int)Input.MousePosition.X, (int)Input.MousePosition.Y);
            for (int i = 0; i < PauseOptions.Length; i++)
            {
                if (GetPauseRowRect(panel, i).Contains(mousePoint) &&
                    Input.IsMouseButtonPressed(MouseButton.Left))
                {
                    selectedSaveLoadOption = i;
                    ExecutePauseOption(i);
                    return;
                }
            }

            if (Input.IsKeyPressed(InputEvent.Enter) || Input.IsKeyPressed(InputEvent.Space))
            {
                ExecutePauseOption(selectedSaveLoadOption);
            }
        }

        private void ExecutePauseOption(int option)
        {
            switch (option)
            {
                case 0:
                    isSaveLoadMenuOpen = false;
                    break;
                case 1:
                    SaveCurrentGame();
                    break;
                case 2:
                    LoadSavedGame();
                    break;
                case 3:
                    isSaveLoadMenuOpen = false;
                    RestartGame();
                    ChangeScene("menu");
                    break;
                case 4:
                    Game1.RequestQuit();
                    break;
            }
        }

        private static Rectangle GetPausePanelRect()
        {
            return new Rectangle(
                Game1.ScreenSize.X / 2 - 210,
                Game1.ScreenSize.Y / 2 - 184,
                420,
                368);
        }

        private static Rectangle GetPauseRowRect(Rectangle panel, int index)
        {
            return new Rectangle(panel.X + 44, panel.Y + 76 + index * 42, panel.Width - 88, 34);
        }

        private void DrawSaveLoadMenu(SpriteBatch spriteBatch, SpriteFont font)
        {
            AssetManager assets = AssetManager.Instance;
            Color textLight = new Color(224, 248, 207);
            Color textMuted = new Color(134, 192, 108);

            Rectangle panel = GetPausePanelRect();
            spriteBatch.Draw(PixelTexture, new Rectangle(0, 0, Game1.ScreenSize.X, Game1.ScreenSize.Y), Color.Black * 0.65f);
            assets.DrawRetroPanel(spriteBatch, panel, 0.96f);

            const string title = "PAUSED";
            Vector2 titleSize = font.MeasureString(title);
            AssetManager.DrawShadowedString(spriteBatch, font, title,
                new Vector2(panel.Center.X - titleSize.X / 2, panel.Y + 26), textLight);

            Point mousePoint = new Point((int)Input.MousePosition.X, (int)Input.MousePosition.Y);
            for (int i = 0; i < PauseOptions.Length; i++)
            {
                Rectangle rowRect = GetPauseRowRect(panel, i);
                bool isSelected = i == selectedSaveLoadOption;
                bool isHighlighted = isSelected || rowRect.Contains(mousePoint);
                if (isHighlighted)
                {
                    assets.DrawRectangle(spriteBatch, rowRect, new Color(48, 104, 80) * 0.85f);
                    assets.DrawHollowRectangle(spriteBatch, rowRect, textLight, 1);
                }

                string row = (isSelected ? "> " : "  ") + PauseOptions[i];
                AssetManager.DrawShadowedString(spriteBatch, font, row,
                    new Vector2(rowRect.X + 16, rowRect.Y + 7), isHighlighted ? textLight : textMuted);
            }

            string footer = !string.IsNullOrEmpty(saveLoadMessage)
                ? saveLoadMessage
                : "[W/S] Select   [Enter/Click] Confirm   [ESC] Resume";
            Color footerColor = !string.IsNullOrEmpty(saveLoadMessage)
                ? new Color(240, 232, 148)
                : textMuted;
            Vector2 footerSize = font.MeasureString(footer);
            AssetManager.DrawShadowedString(spriteBatch, font, footer,
                new Vector2(panel.Center.X - footerSize.X / 2, panel.Bottom - 40), footerColor);
        }

        private void SaveCurrentGame()
        {
            if (hasActiveOverworldScreen)
                CaptureNPCSnapshot(activeOverworldScreen);

            GameSaveData data = new()
            {
                Sanity = player.Sanity,
                ElapsedGameSeconds = elapsedGameSeconds,
                Mission = Services.DialogueSystem?.CurrentMission ?? "",
                HumanDeaths = humanDeaths,
                GhostPopulation = ghostPopulation,
                HasWeapon = hasWeapon,
                StoryFlags = Services.DialogueSystem?.GetStoryFlags() ?? new List<string>()
            };

            foreach (int screen in initializedScreens)
                data.InitializedScreens.Add(screen);

            foreach (var screenEntry in npcSnapshotsByScreen)
            {
                foreach (NPCSnapshot npc in screenEntry.Value)
                    AddNPCCount(data.NPCCounts, screenEntry.Key, npc);
            }

            foreach (var screenEntry in npcCountsByScreen)
                foreach (SavedNPCCount savedCount in screenEntry.Value)
                    AddNPCCount(data.NPCCounts, screenEntry.Key, savedCount);

            foreach (var screenEntry in pendingGhostSplitsByScreen)
            {
                foreach (GhostSplitRequest request in screenEntry.Value)
                {
                    AddNPCCount(data.NPCCounts, screenEntry.Key, request.TextureName,
                        request.DialogueId, isGhost: true, request.Anchor, count: 2);
                }
            }

            SaveSystem.TrySave(data, out saveLoadMessage);
        }

        private bool LoadSavedGame()
        {
            if (!SaveSystem.TryLoad(out GameSaveData data, out saveLoadMessage))
                return false;

            npcSnapshotsByScreen.Clear();
            npcCountsByScreen.Clear();
            initializedScreens.Clear();
            pendingGhostSplitsByScreen.Clear();
            n5RelocationApplied = false;
            foreach (int screen in data.InitializedScreens)
                initializedScreens.Add(screen);

            foreach (SavedNPCCount saved in data.NPCCounts ?? new List<SavedNPCCount>())
            {
                if (!npcCountsByScreen.TryGetValue(saved.Screen, out var list))
                {
                    list = new List<SavedNPCCount>();
                    npcCountsByScreen[saved.Screen] = list;
                }
                AddNPCCount(list, saved);
            }

            isUnderground = false;
            elapsedGameSeconds = Math.Max(0, data.ElapsedGameSeconds);
            humanDeaths = Math.Clamp(data.HumanDeaths, 0, TotalHumanNPCs);
            ghostPopulation = data.GhostPopulation > 0
                ? data.GhostPopulation
                : InitialGhostPopulation;
            hasWeapon = data.HasWeapon;
            ending = EndingType.None;
            selectedEndingOption = 0;
            awaitingEdgeChoice = false;
            pendingEdgeTargetScreen = -1;
            int sharedSanity = Math.Clamp(loopProgress.CurrentSanity, 1, 100);
            int targetSanity = Math.Clamp(Math.Min(data.Sanity, sharedSanity), 1, 100);
            int currentLoss = (int)Math.Floor(elapsedGameSeconds / DayDurationSeconds * 100.0);
            loopStartSanity = targetSanity + currentLoss;
            player.SetSanity(targetSanity);
            Services.DialogueSystem?.SetStoryFlags(data.StoryFlags ?? new List<string>());
            RefreshTrueEndingUnlock();
            Services.DialogueSystem?.SetMission(data.Mission);

            hasActiveOverworldScreen = false;
            restoreNPCsFromSnapshot = false;
            currentOverworldScreen = 1;
            LoadScreen("level1.txt");
            isSaveLoadMenuOpen = false;
            return true;
        }

        private static void AddNPCCount(List<SavedNPCCount> counts, int screen, NPCSnapshot npc)
        {
            SavedNPCCount match = counts.Find(count => count.Screen == screen &&
                count.TextureName == npc.TextureName && count.DialogueId == npc.DialogueId &&
                count.IsGhost == npc.IsGhost && count.AnchorX == npc.PopulationAnchor.X &&
                count.AnchorY == npc.PopulationAnchor.Y);
            if (match == null)
            {
                match = new SavedNPCCount
                {
                    Screen = screen,
                    TextureName = npc.TextureName,
                    DialogueId = npc.DialogueId,
                    IsGhost = npc.IsGhost,
                    AnchorX = npc.PopulationAnchor.X,
                    AnchorY = npc.PopulationAnchor.Y
                };
                counts.Add(match);
            }
            match.Count++;
        }

        private static void AddNPCCount(List<SavedNPCCount> counts, SavedNPCCount saved)
        {
            SavedNPCCount match = counts.Find(count => count.Screen == saved.Screen &&
                count.TextureName == saved.TextureName && count.DialogueId == saved.DialogueId &&
                count.IsGhost == saved.IsGhost && count.AnchorX == saved.AnchorX &&
                count.AnchorY == saved.AnchorY);
            if (match == null)
            {
                match = new SavedNPCCount
                {
                    Screen = saved.Screen,
                    TextureName = saved.TextureName,
                    DialogueId = saved.DialogueId,
                    IsGhost = saved.IsGhost,
                    AnchorX = saved.AnchorX,
                    AnchorY = saved.AnchorY
                };
                counts.Add(match);
            }
            match.Count += Math.Max(0, saved.Count);
        }

        private static void AddNPCCount(List<SavedNPCCount> counts, int screen, SavedNPCCount saved)
        {
            AddNPCCount(counts, new SavedNPCCount
            {
                Screen = screen,
                TextureName = saved.TextureName,
                DialogueId = saved.DialogueId,
                IsGhost = saved.IsGhost,
                Count = saved.Count,
                AnchorX = saved.AnchorX,
                AnchorY = saved.AnchorY
            });
        }

        private static void AddNPCCount(List<SavedNPCCount> counts, int screen,
            string textureName, string dialogueId, bool isGhost, Vector2 anchor, int count)
        {
            AddNPCCount(counts, new SavedNPCCount
            {
                Screen = screen,
                TextureName = textureName,
                DialogueId = dialogueId,
                IsGhost = isGhost,
                Count = count,
                AnchorX = anchor.X,
                AnchorY = anchor.Y
            });
        }

        private bool ProcessPendingEdgeChoice()
        {
            if (!awaitingEdgeChoice)
                return false;

            DialogueSystem dialogue = Services.DialogueSystem;
            if (dialogue?.HasFlag("edge_go") == true)
            {
                dialogue.RemoveFlag("edge_go");
                dialogue.RemoveFlag("edge_stay");
                awaitingEdgeChoice = false;
                int targetScreen = pendingEdgeTargetScreen;
                Vector2 spawn = pendingEdgeSpawn;
                Vector2 transitionDirection = pendingEdgeTransitionDirection;
                BeginScreenTransition(() =>
                {
                    currentOverworldScreen = targetScreen;
                    LoadScreen(GetScreenFileName(targetScreen), spawn);
                }, transitionDirection);
                return true;
            }

            if (dialogue?.HasFlag("edge_stay") == true)
            {
                dialogue.RemoveFlag("edge_stay");
                dialogue.RemoveFlag("edge_go");
                awaitingEdgeChoice = false;
                return true;
            }

            return false;
        }

        private bool TryTriggerEdgeMidpointWarning()
        {
            if (!IsEdgeScreen(currentOverworldScreen) ||
                player.Position.X > Game1.ScreenSize.X / 2f)
                return false;

            string flag = $"edge_midpoint_warning_{currentOverworldScreen}";
            DialogueSystem dialogue = Services.DialogueSystem;
            if (dialogue == null || dialogue.HasFlag(flag))
                return false;

            dialogue.AddFlag(flag);
            dialogue.StartDialogue("EdgeMidpoint");
            return dialogue.IsOpen;
        }

        public void PickUpWeapon(WeaponPickup pickup)
        {
            if (hasWeapon || pickup == null || pickup.IsDead)
                return;

            hasWeapon = true;
            pickup.PickUp();
            Services.DialogueSystem?.StartDialogue("WeaponFound");
        }

        public bool IsWeaponNearby(Player actor)
        {
            return FindNearbyWeapon(actor) != null;
        }

        public bool TryPickUpNearbyWeapon(Player actor)
        {
            WeaponPickup pickup = FindNearbyWeapon(actor);
            if (pickup == null)
                return false;

            PickUpWeapon(pickup);
            return true;
        }

        private WeaponPickup FindNearbyWeapon(Player actor)
        {
            if (actor == null || hasWeapon)
                return null;

            Rectangle playerBounds = actor.GetCollider();
            Rectangle pickupRange = new Rectangle(
                playerBounds.X - 32, playerBounds.Y - 32,
                playerBounds.Width + 64, playerBounds.Height + 64);

            foreach (ColliderEntity entity in GetEntitiesInArea(
                pickupRange, ColliderTag.Interactable))
            {
                if (entity is WeaponPickup pickup)
                    return pickup;
            }

            return null;
        }

        public float GetPlayerAlpha()
        {
            if (!IsEdgeScreen(currentOverworldScreen))
                return 1f;

            float fadeDistance = Math.Max(1, Game1.ScreenSize.X - Grid.TileSize);
            return MathHelper.Clamp(player.Position.X / fadeDistance, 0f, 1f);
        }

        private NPC SpawnN5(Vector2 position)
        {
            if (restoreNPCsFromSnapshot)
                return null;

            bool hasMovedToHouse = Services.DialogueSystem?.HasFlag("n5_moved_to_priest_house") == true;
            if (currentOverworldScreen == 5)
                return hasMovedToHouse ? null : new HumanNPC(position, "N5", "N5");

            if (currentOverworldScreen == 13)
                return hasMovedToHouse ? new HumanNPC(position, "N5", "N5Home") : null;

            return new HumanNPC(position, "N5", "N5");
        }

        private void ApplyN5RelocationIfNeeded()
        {
            if (n5RelocationApplied ||
                Services.DialogueSystem?.HasFlag("n5_moved_to_priest_house") != true)
                return;

            if (hasActiveOverworldScreen && activeOverworldScreen == 5)
                CaptureNPCSnapshot(5);

            foreach (ColliderEntity entity in GetEntitiesWithTag(ColliderTag.NPC))
            {
                if (entity is NPC npc && npc.TextureName == "N5" && npc.DialogueId == "N5")
                    npc.Kill();
            }

            int movedCount = 0;
            if (npcSnapshotsByScreen.TryGetValue(5, out var squareSnapshot))
            {
                for (int i = squareSnapshot.Count - 1; i >= 0; i--)
                {
                    if (squareSnapshot[i].TextureName != "N5")
                        continue;
                    squareSnapshot.RemoveAt(i);
                    movedCount++;
                }
            }

            if (npcCountsByScreen.TryGetValue(5, out var squareCounts))
            {
                for (int i = squareCounts.Count - 1; i >= 0; i--)
                {
                    if (squareCounts[i].TextureName != "N5")
                        continue;
                    movedCount += Math.Max(0, squareCounts[i].Count);
                    squareCounts.RemoveAt(i);
                }
            }

            bool alreadyAtHouse = false;
            if (npcSnapshotsByScreen.TryGetValue(13, out var houseSnapshot))
                foreach (NPCSnapshot npc in houseSnapshot)
                    if (npc.TextureName == "N5") alreadyAtHouse = true;
            if (npcCountsByScreen.TryGetValue(13, out var houseCounts))
                foreach (SavedNPCCount count in houseCounts)
                    if (count.TextureName == "N5" && count.Count > 0) alreadyAtHouse = true;

            if (movedCount > 0 && !alreadyAtHouse)
            {
                Vector2 housePosition = Grid.GridToPixel(new Point(8, 5));
                npcCountsByScreen[13] = new List<SavedNPCCount>
                {
                    new SavedNPCCount
                    {
                        Screen = 13,
                        TextureName = "N5",
                        DialogueId = "N5Home",
                        IsGhost = false,
                        Count = movedCount,
                        AnchorX = housePosition.X,
                        AnchorY = housePosition.Y
                    }
                };
                initializedScreens.Add(13);
            }

            n5RelocationApplied = true;
        }

        public void BeginOwnCorpseInspection()
        {
            Services.DialogueSystem?.StartDialogue("PD");
        }

        public void KillCharacterInFront(Player actor)
        {
            if (!hasWeapon)
            {
                Services.DialogueSystem?.StartDialogue("NeedWeapon");
                return;
            }

            var targets = GetEntitiesInArea(actor.GetTalkCollider(), ColliderTag.NPC);
            if (targets.Count == 0 || targets[0] is not NPC npc)
                return;

            if (npc is GhostNPC ghost)
                RecordGhostDeath(ghost);
            else if (npc is HumanNPC)
            {
                humanDeaths++;
                if (humanDeaths >= TotalHumanNPCs)
                    TriggerEnding(EndingType.NoMansLand);
            }

            npc.Kill();
        }

        private void RecordGhostDeath(GhostNPC ghost)
        {
            if (!pendingGhostSplitsByScreen.TryGetValue(currentOverworldScreen, out var requests))
            {
                requests = new List<GhostSplitRequest>();
                pendingGhostSplitsByScreen[currentOverworldScreen] = requests;
            }

            requests.Add(new GhostSplitRequest(
                ghost.Position, ghost.TextureName, ghost.DialogueId));

            ghostPopulation++;
            if (ghostPopulation >= GhostOverloadThreshold)
                TriggerEnding(EndingType.Overload);
        }

        private bool IsInteriorCell(Point cell)
        {
            if (cell.X <= 0 || cell.X >= Grid.Columns - 1 ||
                cell.Y <= 0 || cell.Y >= Grid.Rows - 1)
                return false;

            Rectangle area = new Rectangle(
                cell.X * Grid.TileSize, cell.Y * Grid.TileSize,
                Grid.TileSize, Grid.TileSize);
            Tile tile = Grid.GetTile(cell);
            return !Grid.IsWall(cell) && IsAreaEmpty(area);
        }

        private void ProcessPendingGhostSplits(int screen)
        {
            if (!pendingGhostSplitsByScreen.TryGetValue(screen, out var requests))
                return;

            foreach (GhostSplitRequest request in requests)
            {
                foreach (Vector2 position in FindGhostSpawnPositions(request.Anchor))
                {
                    AddEntity(new GhostNPC(position, request.TextureName,
                        request.DialogueId, isAdditionalGhost: true,
                        populationAnchor: request.Anchor));
                }
            }

            pendingGhostSplitsByScreen.Remove(screen);
        }

        private List<Vector2> FindGhostSpawnPositions(Vector2 anchor)
        {
            Point anchorTile = Grid.PixelToGrid(anchor);
            var spawnCells = new List<Point>(2);
            Point[] nearbyCells =
            {
                new Point(anchorTile.X - 1, anchorTile.Y),
                new Point(anchorTile.X + 1, anchorTile.Y),
                new Point(anchorTile.X, anchorTile.Y - 1),
                new Point(anchorTile.X, anchorTile.Y + 1)
            };

            foreach (Point cell in nearbyCells)
            {
                if (IsInteriorCell(cell))
                    spawnCells.Add(cell);
                if (spawnCells.Count == 2)
                    break;
            }

            while (spawnCells.Count < 2)
            {
                int nearestDistance = int.MaxValue;
                Point nearestCell = Point.Zero;
                for (int y = 1; y < Grid.Rows - 1; y++)
                {
                    for (int x = 1; x < Grid.Columns - 1; x++)
                    {
                        Point cell = new Point(x, y);
                        if (spawnCells.Contains(cell) || !IsInteriorCell(cell))
                            continue;

                        int distance = Math.Abs(x - anchorTile.X) +
                            Math.Abs(y - anchorTile.Y);
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            nearestCell = cell;
                        }
                    }
                }

                if (nearestDistance == int.MaxValue)
                    break;

                spawnCells.Add(nearestCell);
            }

            var positions = new List<Vector2>(spawnCells.Count);
            foreach (Point cell in spawnCells)
                positions.Add(Grid.GridToPixel(cell));
            return positions;
        }

        private void CaptureNPCSnapshot(int screen)
        {
            npcCountsByScreen.Remove(screen);
            var snapshot = new List<NPCSnapshot>();
            foreach (ColliderEntity entity in GetEntitiesWithTag(ColliderTag.NPC))
            {
                if (entity is not NPC npc || npc.IsDead) continue;

                snapshot.Add(new NPCSnapshot(npc));
            }

            npcSnapshotsByScreen[screen] = snapshot;
        }

        private void RestoreNPCSnapshot(int screen)
        {
            if (npcCountsByScreen.TryGetValue(screen, out var savedCounts))
            {
                var generatedSnapshot = new List<NPCSnapshot>();
                foreach (SavedNPCCount count in savedCounts)
                {
                    for (int i = 0; i < count.Count; i++)
                    {
                        Vector2 anchor = new Vector2(count.AnchorX, count.AnchorY);
                        if (!TryFindEmptyNPCPosition(anchor, out Vector2 position))
                            break;
                        generatedSnapshot.Add(new NPCSnapshot(position, count.TextureName,
                            count.DialogueId, count.IsGhost, count.IsGhost, anchor));
                        AddEntity(count.IsGhost
                            ? new GhostNPC(position, count.TextureName, count.DialogueId,
                                isAdditionalGhost: true, populationAnchor: anchor)
                            : new HumanNPC(position, count.TextureName, count.DialogueId));
                    }
                }
                npcSnapshotsByScreen[screen] = generatedSnapshot;
                npcCountsByScreen.Remove(screen);
                return;
            }

            if (!npcSnapshotsByScreen.TryGetValue(screen, out var snapshot))
                return;

            foreach (NPCSnapshot savedNPC in snapshot)
            {
                NPC npc = savedNPC.IsGhost
                    ? new GhostNPC(savedNPC.Position, savedNPC.TextureName,
                        savedNPC.DialogueId, savedNPC.IsAdditionalGhost,
                        savedNPC.PopulationAnchor)
                    : new HumanNPC(savedNPC.Position, savedNPC.TextureName,
                        savedNPC.DialogueId);
                AddEntity(npc);
            }
        }

        private bool TryFindEmptyNPCPosition(Vector2 anchor, out Vector2 position)
        {
            Point anchorCell = Grid.PixelToGrid(anchor);
            int nearestDistance = int.MaxValue;
            Point nearestCell = Point.Zero;
            for (int y = 1; y < Grid.Rows - 1; y++)
            {
                for (int x = 0; x < Grid.Columns; x++)
                {
                    Point cell = new Point(x, y);
                    if (!IsInteriorCell(cell))
                        continue;

                    int distance = Math.Abs(cell.X - anchorCell.X) +
                        Math.Abs(cell.Y - anchorCell.Y);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestCell = cell;
                    }
                }
            }

            if (nearestDistance == int.MaxValue)
            {
                position = Vector2.Zero;
                return false;
            }

            position = Grid.GridToPixel(nearestCell);
            return true;
        }

        private void RestartGame()
        {
            if (IsGameOver && ending == EndingType.None)
            {
                // Assimilation ending: reset shared sanity if it drained to 0, otherwise apply -20 penalty.
                loopProgress.CurrentSanity = player.Sanity <= 0
                    ? 100
                    : Math.Max(20, player.Sanity - 20);
                SaveLoopProgressSafely();
            }

            player.ResetForNewGame();
            loopStartSanity = Math.Clamp(loopProgress.CurrentSanity, 1, 100);
            player.SetSanity(loopStartSanity);
            elapsedGameSeconds = 0;
            humanDeaths = 0;
            ghostPopulation = InitialGhostPopulation;
            hasWeapon = false;
            ending = EndingType.None;
            selectedEndingOption = 0;
            awaitingEdgeChoice = false;
            pendingEdgeTargetScreen = -1;
            currentOverworldScreen = 1;
            isUnderground = false;
            Services.DialogueSystem?.SetMission("Inspect your body");
            npcSnapshotsByScreen.Clear();
            npcCountsByScreen.Clear();
            initializedScreens.Clear();
            pendingGhostSplitsByScreen.Clear();
            hasActiveOverworldScreen = false;
            restoreNPCsFromSnapshot = false;
            n5RelocationApplied = false;
            Services.DialogueSystem?.SetStoryFlags(Array.Empty<string>());
            RefreshTrueEndingUnlock();
            LoadScreen("level1.txt");
        }

        private sealed class GhostSplitRequest
        {
            public Vector2 Anchor { get; }
            public string TextureName { get; }
            public string DialogueId { get; }

            public GhostSplitRequest(Vector2 anchor, string textureName, string dialogueId)
            {
                Anchor = anchor;
                TextureName = textureName;
                DialogueId = dialogueId;
            }
        }

        private sealed class NPCSnapshot
        {
            public Vector2 Position { get; }
            public string TextureName { get; }
            public string DialogueId { get; }
            public bool IsGhost { get; }
            public bool IsAdditionalGhost { get; }
            public Vector2 PopulationAnchor { get; }

            public NPCSnapshot(NPC npc)
            {
                Position = npc.Position;
                TextureName = npc.TextureName;
                DialogueId = npc.DialogueId;
                IsGhost = npc is GhostNPC;
                if (npc is GhostNPC ghost)
                {
                    IsAdditionalGhost = ghost.IsAdditionalGhost;
                    PopulationAnchor = ghost.PopulationAnchor;
                }
                else
                {
                    PopulationAnchor = npc.Position;
                }
            }

            public NPCSnapshot(Vector2 position, string textureName, string dialogueId,
                bool isGhost, bool isAdditionalGhost, Vector2 populationAnchor)
            {
                Position = position;
                TextureName = textureName;
                DialogueId = dialogueId;
                IsGhost = isGhost;
                IsAdditionalGhost = isAdditionalGhost;
                PopulationAnchor = populationAnchor;
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsGameOver)
            {
                base.Draw(spriteBatch);
                DrawEndingScreen(spriteBatch);
                return;
            }

            if (IsScreenTransitioning && transitionFramesPrepared)
            {
                float progress = MathHelper.Clamp(
                    screenTransitionTimer / ScreenTransitionDuration, 0f, 1f);
                Vector2 screenOffset = new Vector2(Grid.PixelWidth, Grid.PixelHeight);
                Vector2 outgoingOffset = -screenTransitionDirection * screenOffset * progress;
                Vector2 incomingOffset = screenTransitionDirection * screenOffset * (1f - progress);
                Rectangle outgoingDestination = new Rectangle(
                    (int)outgoingOffset.X, (int)outgoingOffset.Y,
                    Grid.PixelWidth, Grid.PixelHeight);
                Rectangle incomingDestination = new Rectangle(
                    (int)incomingOffset.X, (int)incomingOffset.Y,
                    Grid.PixelWidth, Grid.PixelHeight);

                spriteBatch.Draw(outgoingScreen, outgoingDestination, Color.White);
                spriteBatch.Draw(incomingScreen, incomingDestination, Color.White);
                return;
            }

            base.Draw(spriteBatch);
        }

        private (string Title, string Description) GetEndingText()
        {
            return ending switch
            {
                EndingType.NoMansLand => ("NO MAN'S LAND",
                    "No one came to the village anymore.\nIt became a ghost town."),
                EndingType.Overload => ("OVERLOAD",
                    "As the ghost population grew, the village collapsed.\nThat was the last thing you saw."),
                EndingType.Escape => ("ESCAPE",
                    "You reached the edge of the village.\nAs you turned transparent,\nyou saw the sunlight of freedom before slowly disappearing."),
                EndingType.TrueEnding => ("TRUE ENDING",
                    "The truth had been revealed, but nothing could be undone."),
                _ => ("ASSIMILATION",
                    "You stopped searching for answers.\nJust like the others, you had forgotten why you ever cared.")
            };
        }

        private void TriggerEnding(EndingType endingType)
        {
            if (ending == endingType && endingType != EndingType.None)
                return;

            ending = endingType;
            selectedEndingOption = 0;
            if (endingType is EndingType.NoMansLand or EndingType.Overload or EndingType.Escape)
            {
                completedEndings.Add(endingType.ToString());
            }

            int nextSanity = player != null ? player.Sanity - 20 : loopProgress.CurrentSanity - 20;
            loopProgress.CurrentSanity = nextSanity <= 0 ? 100 : Math.Clamp(nextSanity, 1, 100);
            SaveLoopProgressSafely();
        }

        private void SaveLoopProgressSafely()
        {
            try
            {
                SaveSystem.SaveLoopProgress(loopProgress);
            }
            catch (Exception)
            {
            }
        }

        private void UpdateEndingScreen()
        {
            if (Input.IsKeyPressed(InputEvent.Left) || Input.IsKeyPressed(InputEvent.Up))
            {
                selectedEndingOption = (selectedEndingOption + EndingOptions.Length - 1) % EndingOptions.Length;
            }
            else if (Input.IsKeyPressed(InputEvent.Right) || Input.IsKeyPressed(InputEvent.Down))
            {
                selectedEndingOption = (selectedEndingOption + 1) % EndingOptions.Length;
            }

            Rectangle[] buttonRects = GetEndingButtonRects();
            Point mousePoint = new Point((int)Input.MousePosition.X, (int)Input.MousePosition.Y);
            for (int i = 0; i < buttonRects.Length; i++)
            {
                if (buttonRects[i].Contains(mousePoint))
                {
                    if (Input.IsMouseButtonPressed(MouseButton.Left))
                    {
                        selectedEndingOption = i;
                        ExecuteEndingOption(i);
                        return;
                    }
                }
            }

            if (Input.IsKeyPressed(InputEvent.Enter) || Input.IsKeyPressed(InputEvent.Space))
            {
                ExecuteEndingOption(selectedEndingOption);
            }
        }

        private void ExecuteEndingOption(int option)
        {
            if (option == 0)
            {
                RestartGame();
            }
            else
            {
                RestartGame();
                ChangeScene("menu");
            }
        }

        private static Rectangle GetEndingPanelRect()
        {
            const int width = 660;
            const int height = 400;
            return new Rectangle(
                (Game1.ScreenSize.X - width) / 2,
                (Game1.ScreenSize.Y - height) / 2,
                width,
                height);
        }

        private static Rectangle[] GetEndingButtonRects()
        {
            Rectangle panel = GetEndingPanelRect();
            const int btnWidth = 190;
            const int btnHeight = 42;
            const int gap = 28;
            int totalWidth = btnWidth * 2 + gap;
            int startX = panel.Center.X - totalWidth / 2;
            int btnY = panel.Bottom - 92;

            return new[]
            {
                new Rectangle(startX, btnY, btnWidth, btnHeight),
                new Rectangle(startX + btnWidth + gap, btnY, btnWidth, btnHeight)
            };
        }

        private void DrawEndingScreen(SpriteBatch spriteBatch)
        {
            AssetManager assets = AssetManager.Instance;
            SpriteFont font = assets.GetFont();
            if (font == null)
                return;

            Color textLight = new Color(224, 248, 207);
            Color textMuted = new Color(134, 192, 108);
            Color accentGold = new Color(240, 232, 148);
            Color dividerColor = new Color(48, 104, 80);

            assets.DrawRectangle(spriteBatch,
                new Rectangle(0, 0, Game1.ScreenSize.X, Game1.ScreenSize.Y),
                new Color(7, 24, 33) * 0.85f);

            Rectangle panel = GetEndingPanelRect();
            assets.DrawRetroPanel(spriteBatch, panel, 0.96f);

            bool isTrueEnding = ending == EndingType.TrueEnding;
            string badge = isTrueEnding ? "TRUE ENDING" : "ENDING REACHED";
            Vector2 badgeSize = font.MeasureString(badge);
            Rectangle badgeRect = new Rectangle(
                panel.Center.X - ((int)badgeSize.X + 24) / 2,
                panel.Y + 24,
                (int)badgeSize.X + 24,
                (int)badgeSize.Y + 8);
            assets.DrawRectangle(spriteBatch, badgeRect, dividerColor);
            assets.DrawHollowRectangle(spriteBatch, badgeRect, isTrueEnding ? accentGold : textMuted, 1);
            AssetManager.DrawShadowedString(spriteBatch, font, badge,
                new Vector2(badgeRect.X + 12, badgeRect.Y + 4),
                isTrueEnding ? accentGold : textLight);

            (string title, string description) = GetEndingText();
            const float titleScale = 2f;
            Vector2 titleSize = font.MeasureString(title) * titleScale;
            Vector2 titlePos = new Vector2(panel.Center.X - titleSize.X / 2f, badgeRect.Bottom + 18);
            Color titleColor = isTrueEnding ? accentGold : textLight;
            spriteBatch.DrawString(font, title, titlePos + new Vector2(2, 2), new Color(7, 24, 33),
                0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
            spriteBatch.DrawString(font, title, titlePos, titleColor,
                0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

            int dividerY = (int)(titlePos.Y + titleSize.Y + 14);
            assets.DrawRectangle(spriteBatch,
                new Rectangle(panel.X + 48, dividerY, panel.Width - 96, 2), dividerColor);

            int textY = dividerY + 18;
            foreach (string rawLine in description.Split('\n'))
            {
                string line = rawLine.Trim();
                Vector2 lineSize = font.MeasureString(line);
                AssetManager.DrawShadowedString(spriteBatch, font, line,
                    new Vector2(panel.Center.X - lineSize.X / 2f, textY), textLight);
                textY += (int)lineSize.Y + 6;
            }

            Rectangle[] buttonRects = GetEndingButtonRects();
            Point mousePoint = new Point((int)Input.MousePosition.X, (int)Input.MousePosition.Y);
            for (int i = 0; i < EndingOptions.Length; i++)
            {
                Rectangle btn = buttonRects[i];
                bool isSelected = i == selectedEndingOption;
                bool isHighlighted = isSelected || btn.Contains(mousePoint);
                assets.DrawRectangle(spriteBatch, btn,
                    isHighlighted ? dividerColor : new Color(16, 40, 44));
                assets.DrawHollowRectangle(spriteBatch, btn,
                    isHighlighted ? textLight : textMuted, isHighlighted ? 2 : 1);

                string label = (isSelected ? "> " : "") + EndingOptions[i];
                Vector2 labelSize = font.MeasureString(label);
                AssetManager.DrawShadowedString(spriteBatch, font, label,
                    new Vector2(btn.Center.X - labelSize.X / 2f, btn.Center.Y - labelSize.Y / 2f),
                    isHighlighted ? textLight : textMuted);
            }

            const string footer = "[A/D] Select   [Enter / Click] Confirm";
            Vector2 footerSize = font.MeasureString(footer);
            AssetManager.DrawShadowedString(spriteBatch, font, footer,
                new Vector2(panel.Center.X - footerSize.X / 2f, panel.Bottom - 36), textMuted);
        }

        private void RefreshTrueEndingUnlock()
        {
            bool unlocked = completedEndings.Contains(nameof(EndingType.NoMansLand)) &&
                            completedEndings.Contains(nameof(EndingType.Escape)) &&
                            completedEndings.Contains(nameof(EndingType.Overload));
            if (unlocked)
                Services.DialogueSystem?.AddFlag("true_ending_unlocked");
            else
                Services.DialogueSystem?.RemoveFlag("true_ending_unlocked");
        }

        public void PrepareScreenTransition(SpriteBatch spriteBatch)
        {
            if (!IsScreenTransitioning || transitionFramesPrepared)
            {
                return;
            }

            CaptureScreen(spriteBatch, outgoingScreen);
            pendingScreenTransition();
            CommitPendingEntities();
            CaptureScreen(spriteBatch, incomingScreen);
            transitionFramesPrepared = true;
        }

        private void CaptureScreen(SpriteBatch spriteBatch, RenderTarget2D target)
        {
            GraphicsDevice graphicsDevice = spriteBatch.GraphicsDevice;
            RenderTarget2D previousTarget = null;
            RenderTargetBinding[] previousBindings = graphicsDevice.GetRenderTargets();
            if (previousBindings.Length > 0)
                previousTarget = previousBindings[0].RenderTarget as RenderTarget2D;

            graphicsDevice.SetRenderTarget(target);
            graphicsDevice.Clear(Color.CornflowerBlue);

            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            base.Draw(spriteBatch);
            spriteBatch.End();

            graphicsDevice.SetRenderTarget(previousTarget);
        }

        private void LoadScreen(string fileName, Vector2? playerPosition = null)
        {
            bool targetIsOverworld = !string.Equals(
                Path.GetFileName(fileName), "underground.txt", StringComparison.OrdinalIgnoreCase);
            int targetScreen = currentOverworldScreen;

            if (hasActiveOverworldScreen)
                CaptureNPCSnapshot(activeOverworldScreen);

            ResetLevel();
            Grid.FloorStyle = GetFloorStyleForScreen(targetIsOverworld, targetScreen);
            if (targetIsOverworld)
            {
                AddHouseBoundaryOverlays(targetScreen);
            }
            hasCaveEntrance = false;
            hasCaveExit = false;
            restoreNPCsFromSnapshot = targetIsOverworld &&
                initializedScreens.Contains(targetScreen);
            LoadLevel(fileName);

            if (player == null)
            {
                throw new InvalidOperationException($"Level '{fileName}' does not contain a player spawn ('P').");
            }

            if (!ContainsEntity(player))
            {
                AddEntity(player);
            }

            if (playerPosition.HasValue)
            {
                player.Position = playerPosition.Value;
            }

            if (targetIsOverworld)
            {
                initializedScreens.Add(targetScreen);
                if (restoreNPCsFromSnapshot)
                    RestoreNPCSnapshot(targetScreen);
                ProcessPendingGhostSplits(targetScreen);
                activeOverworldScreen = targetScreen;
                hasActiveOverworldScreen = true;
            }
            else
            {
                hasActiveOverworldScreen = false;
            }

            restoreNPCsFromSnapshot = false;
        }

        private static string GetScreenFileName(int screen)
        {
            if (screen < 0 || screen >= ScreenFiles.Length)
                throw new ArgumentOutOfRangeException(nameof(screen), screen, "Unknown map screen.");
            return ScreenFiles[screen];
        }

        private void BeginScreenTransition(Action transitionAction, Vector2 direction)
        {
            pendingScreenTransition = transitionAction;
            screenTransitionDirection = direction;
            screenTransitionTimer = 0f;
            transitionFramesPrepared = false;
        }

        private void UpdateScreenTransition(GameTime gameTime)
        {
            if (!transitionFramesPrepared)
            {
                return;
            }

            screenTransitionTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (screenTransitionTimer >= ScreenTransitionDuration)
            {
                pendingScreenTransition = null;
                transitionFramesPrepared = false;
                screenTransitionTimer = 0f;
            }
        }

        private bool IsPlayerAt(Vector2 markerPosition)
        {
            Rectangle marker = new Rectangle(
                (int)markerPosition.X,
                (int)markerPosition.Y,
                Grid.TileSize,
                Grid.TileSize);
            return player.GetCollider().Intersects(marker);
        }
        private void TryTransitionAtScreenEdge()
        {
            Rectangle bounds = player.GetCollider();
            int direction;
            if (bounds.Left < 0)
            {
                direction = 0;
            }
            else if (bounds.Right > Game1.ScreenSize.X)
            {
                direction = 1;
            }
            else if (bounds.Top < 0)
            {
                direction = 2;
            }
            else if (bounds.Bottom > Grid.PixelHeight)
            {
                direction = 3;
            }
            else
            {
                return;
            }

            int nextScreen = ScreenNeighbors[currentOverworldScreen, direction];

            if (nextScreen == 13 &&
                Services.DialogueSystem?.HasFlag("n5_moved_to_priest_house") != true)
            {
                ClampPlayerInsideCurrentScreen(direction);
                Services.DialogueSystem?.StartDialogue("PriestHouseBlocked");
                return;
            }

            if (nextScreen == -1)
            {
                if (direction == 0 && IsEdgeScreen(currentOverworldScreen))
                {
                    TriggerEnding(EndingType.Escape);
                    return;
                }

                Vector2 pos = player.Position;

                if (direction == 0)
                    pos.X = -player.ColliderOffset.X;
                else if (direction == 1) 
                    pos.X = Game1.ScreenSize.X - player.ColliderOffset.X - player.ColliderSize.X;
                else if (direction == 2) 
                    pos.Y = -player.ColliderOffset.Y;
                else if (direction == 3)
                    pos.Y = Grid.PixelHeight - player.ColliderOffset.Y - player.ColliderSize.Y;

                player.Position = pos;
                return;
            }

            Vector2 spawn = player.Position;
            if (direction == 0)
            {
                spawn.X = Grid.PixelWidth - player.ColliderOffset.X -
                    player.ColliderSize.X - player.Speed;
            }
            else if (direction == 1)
            {
                spawn.X = player.Speed - player.ColliderOffset.X;
            }
            else if (direction == 2)
            {
                spawn.Y = Grid.PixelHeight - player.ColliderOffset.Y -
                    player.ColliderSize.Y - player.Speed;
            }
            else
            {
                spawn.Y = player.Speed - player.ColliderOffset.Y;
            }

            Vector2 transitionDirection = direction switch
            {
                0 => new Vector2(-1, 0),
                1 => new Vector2(1, 0),
                2 => new Vector2(0, -1),
                _ => new Vector2(0, 1)
            };
            bool enteringEdge = IsRiverScreen(currentOverworldScreen) && IsEdgeScreen(nextScreen);

            if (enteringEdge)
            {
                pendingEdgeTargetScreen = nextScreen;
                pendingEdgeSpawn = spawn;
                pendingEdgeTransitionDirection = transitionDirection;
                awaitingEdgeChoice = true;
                ClampPlayerInsideCurrentScreen(direction);
                Services.DialogueSystem?.StartDialogue("EdgeWarning");
                return;
            }

            BeginScreenTransition(() =>
            {
                currentOverworldScreen = nextScreen;
                LoadScreen(GetScreenFileName(currentOverworldScreen), spawn);
            }, transitionDirection);
        }

        private void ClampPlayerInsideCurrentScreen(int direction)
        {
            Vector2 position = player.Position;
            if (direction == 0)
                position.X = -player.ColliderOffset.X;
            else if (direction == 1)
                position.X = Game1.ScreenSize.X - player.ColliderOffset.X - player.ColliderSize.X;
            else if (direction == 2)
                position.Y = -player.ColliderOffset.Y;
            else
                position.Y = Grid.PixelHeight - player.ColliderOffset.Y - player.ColliderSize.Y;

            player.Position = position;
        }

        private static bool IsEdgeScreen(int screen)
        {
            return screen == 6 || screen == 7 || screen == 8;
        }

        private static bool IsRiverScreen(int screen)
        {
            return screen == 0 || screen == 3 || screen == 9;
        }

        private static GridFloorStyle GetFloorStyleForScreen(bool isOverworld, int screen)
        {
            if (!isOverworld)
                return GridFloorStyle.Cave;

            return screen switch
            {
                1 or 4 or 13 => GridFloorStyle.HomeWood,
                12 => GridFloorStyle.StoneFloor,
                _ => GridFloorStyle.Grass
            };
        }

        private void AddHouseBoundaryOverlays(int screen)
        {
            const int houseWidth = 96 * 4;
            const int houseDepth = 18 * 4;

            if (screen == 10)
            {
                // Top boundary leading into screen 4 (Host's house), centered on the '+' path (cols 6..8).
                Grid.AddOverlay("house",
                    new Rectangle(480, houseDepth / 2, houseWidth, houseDepth));
            }
            else if (screen == 11 || screen == 5)
            {
                // Right boundary leading into screen 12 (Temple) or screen 13 (Priest's house),
                // rotated +90 deg so the entrance faces left toward the street/square (rows 5..6).
                Grid.AddOverlay("house",
                    new Rectangle(Grid.PixelWidth - houseDepth / 2, 384, houseWidth, houseDepth),
                    MathHelper.PiOver2);
            }
        }
    }
}
