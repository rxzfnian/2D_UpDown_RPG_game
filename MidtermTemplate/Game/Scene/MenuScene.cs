using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public class MenuScene : Scene
    {
        private const string GameTitle = "HOLLOW VILLAGE";
        private const string GameSubtitle = "A Top-Down Mystery RPG";

        private static readonly string[] MenuOptions = { "NEW GAME", "LOAD GAME", "SCREEN SIZE", "QUIT" };

        private SpriteFont font;
        private int selectedOption;
        private bool hasSaveFile;
        private string statusMessage = "";

        public override void Initialize(GraphicsDevice graphicsDevice)
        {
            base.Initialize(graphicsDevice);
            font = AssetManager.Instance.GetFont();
            OnEnter();
        }

        public override void OnEnter()
        {
            hasSaveFile = File.Exists(SaveSystem.SavePath);
            selectedOption = 0;
            statusMessage = "";
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (Input.IsKeyPressed(InputEvent.Up))
            {
                selectedOption = (selectedOption + MenuOptions.Length - 1) % MenuOptions.Length;
                statusMessage = "";
            }
            else if (Input.IsKeyPressed(InputEvent.Down))
            {
                selectedOption = (selectedOption + 1) % MenuOptions.Length;
                statusMessage = "";
            }

            Rectangle panel = GetPanelRect();
            Point mousePoint = new Point((int)Input.MousePosition.X, (int)Input.MousePosition.Y);
            for (int i = 0; i < MenuOptions.Length; i++)
            {
                if (GetRowRect(panel, i).Contains(mousePoint) &&
                    Input.IsMouseButtonPressed(MouseButton.Left))
                {
                    selectedOption = i;
                    ExecuteMenuOption(i);
                    return;
                }
            }

            if (Input.IsKeyPressed(InputEvent.Enter) || Input.IsKeyPressed(InputEvent.Space))
            {
                ExecuteMenuOption(selectedOption);
            }
        }

        private void ExecuteMenuOption(int option)
        {
            switch (option)
            {
                case 0:
                    Services.GameLevelScene?.StartNewGameFromTitle();
                    ChangeScene("level4");
                    break;
                case 1:
                {
                    string message = "";
                    if (Services.GameLevelScene != null &&
                        Services.GameLevelScene.TryLoadFromTitle(out message))
                    {
                        ChangeScene("level4");
                    }
                    else
                    {
                        statusMessage = string.IsNullOrEmpty(message) ? "No save file found." : message;
                    }
                    break;
                }
                case 2:
                    GameDisplay.ChangeScale(1);
                    break;
                case 3:
                    Game1.RequestQuit();
                    break;
            }
        }

        private static Rectangle GetPanelRect()
        {
            const int width = 560;
            const int height = 480;
            return new Rectangle(
                (Game1.ScreenSize.X - width) / 2,
                (Game1.ScreenSize.Y - height) / 2,
                width,
                height);
        }

        private static Rectangle GetRowRect(Rectangle panel, int index)
        {
            return new Rectangle(panel.X + 95, panel.Y + 170 + index * 50, panel.Width - 190, 38);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);

            AssetManager assets = AssetManager.Instance;
            if (assets == null || font == null)
                return;

            Color textLight = new Color(224, 248, 207);
            Color textMuted = new Color(134, 192, 108);
            Color accentGold = new Color(240, 232, 148);
            Color accentBg = new Color(48, 104, 80);

            Rectangle outerFrame = new Rectangle(16, 16, Game1.ScreenSize.X - 32, Game1.ScreenSize.Y - 32);
            assets.DrawHollowRectangle(spriteBatch, outerFrame, accentBg, 2);

            Rectangle panel = GetPanelRect();
            assets.DrawRetroPanel(spriteBatch, panel, 0.96f);

            const float titleScale = 2f;
            Vector2 titleSize = font.MeasureString(GameTitle) * titleScale;
            Vector2 titlePos = new Vector2(panel.Center.X - titleSize.X / 2f, panel.Y + 38);
            spriteBatch.DrawString(font, GameTitle, titlePos + new Vector2(2, 2), new Color(7, 24, 33),
                0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
            spriteBatch.DrawString(font, GameTitle, titlePos, textLight,
                0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

            Vector2 subtitleSize = font.MeasureString(GameSubtitle);
            AssetManager.DrawShadowedString(spriteBatch, font, GameSubtitle,
                new Vector2(panel.Center.X - subtitleSize.X / 2f, titlePos.Y + titleSize.Y + 12), textMuted);

            assets.DrawRectangle(spriteBatch,
                new Rectangle(panel.X + 48, panel.Y + 150, panel.Width - 96, 2), accentBg);

            Point mousePoint = new Point((int)Input.MousePosition.X, (int)Input.MousePosition.Y);
            for (int i = 0; i < MenuOptions.Length; i++)
            {
                Rectangle rowRect = GetRowRect(panel, i);
                bool isSelected = i == selectedOption;
                bool isHighlighted = isSelected || rowRect.Contains(mousePoint);
                bool isDisabledLoad = i == 1 && !hasSaveFile;

                assets.DrawRectangle(spriteBatch, rowRect,
                    isHighlighted ? accentBg : new Color(16, 40, 44));
                assets.DrawHollowRectangle(spriteBatch, rowRect,
                    isHighlighted ? textLight : textMuted, isHighlighted ? 2 : 1);

                string labelText = isDisabledLoad ? "LOAD GAME (No Save)" : MenuOptions[i];
                if (i == 2)
                    labelText = $"SCREEN SIZE: {GameDisplay.ScaleLabel}";
                string label = (isSelected ? "> " : "  ") + labelText;
                Color labelColor = isDisabledLoad
                    ? (isHighlighted ? textMuted : new Color(72, 118, 92))
                    : (isHighlighted ? textLight : textMuted);
                Vector2 labelSize = font.MeasureString(label);
                AssetManager.DrawShadowedString(spriteBatch, font, label,
                    new Vector2(rowRect.Center.X - labelSize.X / 2f, rowRect.Center.Y - labelSize.Y / 2f),
                    labelColor);
            }

            if (!string.IsNullOrEmpty(statusMessage))
            {
                Vector2 statusSize = font.MeasureString(statusMessage);
                AssetManager.DrawShadowedString(spriteBatch, font, statusMessage,
                    new Vector2(panel.Center.X - statusSize.X / 2f, panel.Bottom - 62), accentGold);
            }

            const string footer = "[W/S] Select   [Enter / Click] Confirm   [+/-] Resize";
            Vector2 footerSize = font.MeasureString(footer);
            AssetManager.DrawShadowedString(spriteBatch, font, footer,
                new Vector2(panel.Center.X - footerSize.X / 2f, panel.Bottom - 34), textMuted);
        }
    }
}
