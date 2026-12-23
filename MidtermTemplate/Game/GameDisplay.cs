using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MidtermTemplate
{
    public static class GameDisplay
    {
        private static readonly float[] ScaleOptions = { 1f, 1.25f, 1.5f, 1.75f, 2f };
        private static int scaleIndex = 1;
        private static bool pendingApply;

        public static float Scale => ScaleOptions[scaleIndex];
        public static int WindowWidth => (int)(Game1.ScreenSize.X * Scale);
        public static int WindowHeight => (int)(Game1.ScreenSize.Y * Scale);
        public static string ScaleLabel => $"{Scale * 100:0}%";

        public static void Apply(GraphicsDeviceManager graphics)
        {
            graphics.PreferredBackBufferWidth = WindowWidth;
            graphics.PreferredBackBufferHeight = WindowHeight;
            graphics.ApplyChanges();
        }

        public static void ChangeScale(int direction)
        {
            int nextIndex = Math.Clamp(scaleIndex + direction, 0, ScaleOptions.Length - 1);
            if (nextIndex != scaleIndex)
            {
                scaleIndex = nextIndex;
                pendingApply = true;
            }
        }

        public static bool ConsumePendingApply()
        {
            bool shouldApply = pendingApply;
            pendingApply = false;
            return shouldApply;
        }

        public static float LogicalMouseX(int windowX, int backBufferWidth)
        {
            return backBufferWidth <= 0 ? windowX : windowX * Game1.ScreenSize.X / (float)backBufferWidth;
        }

        public static float LogicalMouseY(int windowY, int backBufferHeight)
        {
            return backBufferHeight <= 0 ? windowY : windowY * Game1.ScreenSize.Y / (float)backBufferHeight;
        }
    }
}
