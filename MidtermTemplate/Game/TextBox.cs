using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MidtermTemplate
{
    public class TextBox
    {
        private static readonly Color TextPrimary = new(224, 248, 207);
        private static readonly Color TextMuted = new(134, 192, 108);
        private static readonly Color SpeakerBg = new(48, 104, 80);
        private static readonly Color PortraitBg = new(16, 40, 44);
        private static readonly Color ChoiceHighlight = new(48, 104, 80);

        public Vector2 Position { get; set; }
        public string Text { get; private set; } = "";

        private string speaker = "";
        private string bodyText = "";
        private string footerHint = "";
        private string portraitTextureName;
        private readonly List<string> choices = new();
        private readonly List<Rectangle> choiceBounds = new();
        private int selectedChoiceIndex;
        private bool isStructured;

        public TextBox(Vector2 position, string text = "")
        {
            Position = position;
            SetText(text);
        }

        public void SetText(string text)
        {
            isStructured = false;
            Text = text ?? "";
            speaker = "";
            bodyText = Text;
            footerHint = "";
            portraitTextureName = null;
            choices.Clear();
            choiceBounds.Clear();
            selectedChoiceIndex = 0;
        }

        public void SetDialogue(
            string speakerName,
            string body,
            IReadOnlyList<string> options,
            int selectedIndex,
            string footer,
            string portraitName)
        {
            isStructured = true;
            speaker = speakerName ?? "";
            bodyText = (body ?? "").Trim('\r', '\n');
            footerHint = footer ?? "";
            portraitTextureName = string.IsNullOrWhiteSpace(portraitName) ? null : portraitName;
            selectedChoiceIndex = selectedIndex;

            choices.Clear();
            if (options != null)
            {
                foreach (string option in options)
                {
                    choices.Add(option ?? "");
                }
            }

            choiceBounds.Clear();
            Text = bodyText;
        }

        public int GetChoiceIndexAt(Vector2 screenPoint)
        {
            Point point = new Point((int)screenPoint.X, (int)screenPoint.Y);
            for (int i = 0; i < choiceBounds.Count; i++)
            {
                if (choiceBounds[i].Contains(point))
                    return i;
            }
            return -1;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            AssetManager assets = AssetManager.Instance;
            SpriteFont font = assets?.GetFont();
            if (assets == null || font == null)
                return;

            if (!isStructured && string.IsNullOrEmpty(Text))
                return;
            if (isStructured && string.IsNullOrEmpty(bodyText) && choices.Count == 0 && string.IsNullOrEmpty(speaker))
                return;

            const int outerMargin = 24;
            const int padding = 16;
            const int portraitFrameWidth = 132;
            const int portraitFrameMinHeight = 148;
            const int portraitGap = 16;

            int boxX = outerMargin;
            int boxWidth = Game1.ScreenSize.X - outerMargin * 2;
            bool hasPortrait = !string.IsNullOrEmpty(portraitTextureName);
            int textX = boxX + padding + (hasPortrait ? portraitFrameWidth + portraitGap : 0);
            float maxTextWidth = boxX + boxWidth - padding - textX;

            string wrappedBody = WrapText(bodyText, font, maxTextWidth);
            Vector2 bodySize = string.IsNullOrEmpty(wrappedBody) ? Vector2.Zero : font.MeasureString(wrappedBody);

            int speakerHeight = string.IsNullOrEmpty(speaker) ? 0 : (int)font.MeasureString(speaker).Y + 12;
            int lineHeight = Math.Max(22, (int)Math.Ceiling(font.MeasureString("A").Y) + 4);
            int choicesHeight = choices.Count > 0 ? choices.Count * (lineHeight + 4) + 8 : 0;
            int footerHeight = string.IsNullOrEmpty(footerHint) ? 0 : lineHeight + 6;

            int rightContentHeight = speakerHeight + (int)bodySize.Y + (choices.Count > 0 ? 10 : 0) + choicesHeight + footerHeight;
            int minBoxHeight = hasPortrait ? portraitFrameMinHeight + padding * 2 : 124;
            int boxHeight = Math.Max(minBoxHeight, rightContentHeight + padding * 2);
            int boxY = Game1.ScreenSize.Y - boxHeight - 20;

            Rectangle box = new Rectangle(boxX, boxY, boxWidth, boxHeight);
            assets.DrawRetroPanel(spriteBatch, box, 0.94f);

            if (hasPortrait)
            {
                int portraitHeight = boxHeight - padding * 2;
                Rectangle portraitFrame = new Rectangle(boxX + padding, boxY + padding, portraitFrameWidth, portraitHeight);
                assets.DrawRectangle(spriteBatch, portraitFrame, PortraitBg);
                assets.DrawHollowRectangle(spriteBatch, portraitFrame, TextMuted, 2);

                Texture2D portraitTex = assets.GetTexture(portraitTextureName);
                DrawPortraitInsideFrame(spriteBatch, portraitTex, portraitFrame);
            }

            int cursorY = boxY + padding;
            if (!string.IsNullOrEmpty(speaker))
            {
                Vector2 speakerSize = font.MeasureString(speaker);
                Rectangle speakerTag = new Rectangle(
                    textX,
                    cursorY,
                    (int)speakerSize.X + 16,
                    (int)speakerSize.Y + 6);
                assets.DrawRectangle(spriteBatch, speakerTag, SpeakerBg);
                assets.DrawHollowRectangle(spriteBatch, speakerTag, TextMuted, 1);
                AssetManager.DrawShadowedString(spriteBatch, font, speaker,
                    new Vector2(speakerTag.X + 8, speakerTag.Y + 3), TextPrimary);
                cursorY += speakerTag.Height + 8;
            }

            if (!string.IsNullOrEmpty(wrappedBody))
            {
                AssetManager.DrawShadowedString(spriteBatch, font, wrappedBody,
                    new Vector2(textX, cursorY), TextPrimary);
                cursorY += (int)bodySize.Y + 10;
            }

            choiceBounds.Clear();
            int choiceWidth = (int)maxTextWidth;
            for (int i = 0; i < choices.Count; i++)
            {
                bool isSelected = i == selectedChoiceIndex;
                Rectangle rowRect = new Rectangle(textX, cursorY, choiceWidth, lineHeight + 2);
                choiceBounds.Add(rowRect);

                if (isSelected)
                {
                    assets.DrawRectangle(spriteBatch, rowRect, ChoiceHighlight * 0.85f);
                    assets.DrawHollowRectangle(spriteBatch, rowRect, TextPrimary, 1);
                }

                string label = (isSelected ? "> " : "  ") + choices[i];
                Color optionColor = isSelected ? TextPrimary : TextMuted;
                AssetManager.DrawShadowedString(spriteBatch, font, label,
                    new Vector2(rowRect.X + 8, rowRect.Y + 2), optionColor);
                cursorY += lineHeight + 4;
            }

            if (!string.IsNullOrEmpty(footerHint))
            {
                Vector2 hintSize = font.MeasureString(footerHint);
                Vector2 hintPos = new Vector2(
                    box.Right - padding - hintSize.X,
                    box.Bottom - padding - hintSize.Y);
                AssetManager.DrawShadowedString(spriteBatch, font, footerHint, hintPos, TextMuted);
            }
        }

        private static void DrawPortraitInsideFrame(SpriteBatch spriteBatch, Texture2D portrait, Rectangle frame)
        {
            if (portrait == null)
                return;

            const int inset = 6;
            int maxW = Math.Max(1, frame.Width - inset * 2);
            int maxH = Math.Max(1, frame.Height - inset * 2);
            float scale = Math.Min((float)maxW / portrait.Width, (float)maxH / portrait.Height);
            int drawW = Math.Max(1, (int)Math.Round(portrait.Width * scale));
            int drawH = Math.Max(1, (int)Math.Round(portrait.Height * scale));

            Rectangle dest = new Rectangle(
                frame.X + (frame.Width - drawW) / 2,
                frame.Bottom - inset - drawH,
                drawW,
                drawH);
            spriteBatch.Draw(portrait, dest, Color.White);
        }

        private static string WrapText(string text, SpriteFont font, float maxWidth)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            var wrappedLines = new List<string>();
            foreach (string paragraph in text.Replace("\r", "").Split('\n'))
            {
                if (paragraph.Length == 0)
                {
                    wrappedLines.Add("");
                    continue;
                }

                string line = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : $"{line} {word}";
                    if (line.Length > 0 && font.MeasureString(candidate).X > maxWidth)
                    {
                        wrappedLines.Add(line);
                        line = word;
                    }
                    else
                    {
                        line = candidate;
                    }
                }
                wrappedLines.Add(line);
            }

            return string.Join("\n", wrappedLines);
        }
    }
}
