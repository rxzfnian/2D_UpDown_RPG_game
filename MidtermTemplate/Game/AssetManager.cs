using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace MidtermTemplate
{
    public class AssetManager
    {
        public static AssetManager Instance { get; private set; }

        private ContentManager content;
        private GraphicsDevice graphicsDevice;
        private Dictionary<string, Texture2D> textures = new();
        private Dictionary<string, SpriteFont> fonts = new();

        private static readonly Dictionary<string, string> TextureAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            { "N1", "Young_boy" },
            { "N3", "YoungWoman" },
            { "N4", "Host" },
            { "N5", "OldMan" }
        };

        public Texture2D Pixel { get; private set; }

        public AssetManager(ContentManager content, GraphicsDevice device)
        {
            Instance = this;
            Services.AssetManager = this;
            this.content = content;
            this.graphicsDevice = device;

            Pixel = new Texture2D(graphicsDevice, 1, 1);
            Pixel.SetData(new[] { Color.White });
            Engine.Scene.PixelTexture = Pixel;

            LoadTextureSafely("P");
            LoadTextureSafely("PD");
            LoadTextureSafely("N1");
            LoadTextureSafely("N2");
            LoadTextureSafely("N3");
            LoadTextureSafely("N4");
            LoadTextureSafely("N5");
            LoadTextureSafely("Player");
            LoadTextureSafely("box");
            LoadTextureSafely("house");
            LoadTextureSafely("homeground1");
            LoadTextureSafely("homeground2");
            LoadTextureSafely("bed");
            LoadTextureSafely("bedside");
            LoadTextureSafely("grass1");
            LoadTextureSafely("grass2");
            LoadTextureSafely("grass3");
            LoadTextureSafely("grass4");
            LoadTextureSafely("road");
            LoadTextureSafely("road1");
            LoadTextureSafely("road2");
            LoadTextureSafely("road3");
            LoadTextureSafely("road4");
            LoadTextureSafely("road5");
            LoadTextureSafely("bridge");
            LoadTextureSafely("tree");
            LoadTextureSafely("river");
            LoadTextureSafely("river2");
            LoadTextureSafely("river3");
            LoadTextureSafely("river4");
            LoadTextureSafely("Host_NB");
            LoadTextureSafely("OldMan_2_NB");
            LoadTextureSafely("YoungWoman_NB");
            LoadTextureSafely("Young_boy_NB");
            LoadFontSafely("File");
        }

        public void LoadTextureSafely(string name)
        {
            string resolvedName = TextureAliases.TryGetValue(name, out string alias)
                ? alias
                : name;

            if (TryLoadTextureFromNewAsset(resolvedName, out Texture2D fileTexture))
            {
                textures[name] = fileTexture;
                return;
            }

            try
            {
                Texture2D tex = content.Load<Texture2D>(resolvedName);
                textures[name] = tex;
            }
            catch
            {
                Texture2D fallback = new Texture2D(graphicsDevice, 32, 32);
                Color[] colorData = new Color[32 * 32];
                for (int i = 0; i < colorData.Length; i++) colorData[i] = Color.Magenta;
                fallback.SetData(colorData);
                textures[name] = fallback;
            }
        }

        private bool TryLoadTextureFromNewAsset(string name, out Texture2D texture)
        {
            texture = null;
            string fileName = Path.GetFileName(name) + ".png";
            string path = Path.Combine(AppContext.BaseDirectory, "NewAsset", fileName);
            if (!File.Exists(path))
            {
                path = Path.Combine(Directory.GetCurrentDirectory(), "NewAsset", fileName);
            }

            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                using FileStream stream = File.OpenRead(path);
                texture = Texture2D.FromStream(graphicsDevice, stream);
                PremultiplyAlpha(texture);
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                                               exception is UnauthorizedAccessException ||
                                               exception is InvalidOperationException)
            {
                texture?.Dispose();
                texture = null;
                return false;
            }
        }

        private static void PremultiplyAlpha(Texture2D texture)
        {
            Color[] pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                if (c.A < 255)
                {
                    pixels[i] = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
                }
            }
            texture.SetData(pixels);
        }

        public void LoadFontSafely(string name)
        {
            try
            {
                SpriteFont font = content.Load<SpriteFont>(name);
                fonts[name] = font;
            }
            catch { }
        }

        public Texture2D GetTexture(string name)
        {
            if (textures.TryGetValue(name, out var tex)) return tex;
            LoadTextureSafely(name);
            return textures[name];
        }

        public SpriteFont GetFont(string name = "File")
        {
            if (fonts.TryGetValue(name, out var font)) return font;
            return null;
        }

        public void DrawRectangle(SpriteBatch spriteBatch, Rectangle rect, Color color)
        {
            spriteBatch.Draw(Pixel, rect, color);
        }

        public void DrawHollowRectangle(SpriteBatch spriteBatch, Rectangle rect, Color color, int thickness = 2)
        {
            spriteBatch.Draw(Pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
            spriteBatch.Draw(Pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
            spriteBatch.Draw(Pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
            spriteBatch.Draw(Pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
        }

        public void DrawRetroPanel(SpriteBatch spriteBatch, Rectangle rect, float backgroundAlpha = 0.92f)
        {
            Color bg = new Color(7, 24, 33) * backgroundAlpha;
            Color outerBorder = new Color(224, 248, 207);
            Color innerBorder = new Color(48, 104, 80);

            DrawRectangle(spriteBatch, rect, bg);
            DrawHollowRectangle(spriteBatch, rect, outerBorder, 2);

            if (rect.Width > 8 && rect.Height > 8)
            {
                Rectangle innerRect = new Rectangle(rect.X + 3, rect.Y + 3, rect.Width - 6, rect.Height - 6);
                DrawHollowRectangle(spriteBatch, innerRect, innerBorder, 1);
            }
        }

        public static void DrawShadowedString(SpriteBatch spriteBatch, SpriteFont font, string text,
            Vector2 position, Color color)
        {
            if (font == null || string.IsNullOrEmpty(text))
                return;

            spriteBatch.DrawString(font, text, position + new Vector2(1, 1), new Color(7, 24, 33));
            spriteBatch.DrawString(font, text, position, color);
        }
    }
}
