using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MidtermTemplate;

namespace Engine
{
    public class Button
    {
        public Rectangle Bounds { get; set; }
        public string Text { get; set; }
        public Action OnClick { get; set; }
        public Color NormalColor { get; set; } = Color.DarkSlateGray;
        public Color HoverColor { get; set; } = Color.Teal;
        public Color TextColor { get; set; } = Color.White;

        private bool isHovered = false;

        public Button(Rectangle bounds, string text, Action onClick = null)
        {
            Bounds = bounds;
            Text = text;
            OnClick = onClick;
        }

        public void Update()
        {
            Vector2 mousePos = Input.MousePosition;
            isHovered = Bounds.Contains((int)mousePos.X, (int)mousePos.Y);

            if (isHovered && Input.IsMouseButtonPressed(MouseButton.Left))
            {
                OnClick?.Invoke();
            }
        }

        public void Draw(SpriteBatch spriteBatch, SpriteFont font)
        {
            if (Scene.PixelTexture != null)
            {
                Color boxColor = isHovered ? HoverColor : NormalColor;
                spriteBatch.Draw(Scene.PixelTexture, Bounds, boxColor);

                Rectangle border = new Rectangle(Bounds.X + 2, Bounds.Y + 2, Bounds.Width - 4, Bounds.Height - 4);
                spriteBatch.Draw(Scene.PixelTexture, border, boxColor * 0.8f);
            }

            if (font != null && !string.IsNullOrEmpty(Text))
            {
                Vector2 textSize = font.MeasureString(Text);
                Vector2 textPos = new Vector2(
                    Bounds.X + (Bounds.Width - textSize.X) / 2f,
                    Bounds.Y + (Bounds.Height - textSize.Y) / 2f
                );
                spriteBatch.DrawString(font, Text, textPos, TextColor);
            }
        }
    }
}
