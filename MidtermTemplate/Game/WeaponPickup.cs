using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public sealed class WeaponPickup : ColliderEntity
    {
        public WeaponPickup(Vector2 position)
            : base(AssetManager.Instance?.GetTexture("box") ?? Engine.Scene.PixelTexture,
                position, new Vector2(18, 18), new Vector2(28, 28), ColliderTag.Interactable)
        {
        }

        public void PickUp()
        {
            IsDead = true;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Texture2D boxTexture = AssetManager.Instance?.GetTexture("box") ?? Texture;
            if (boxTexture == null)
                return;

            const int drawSize = 48;
            int offset = (Engine.Grid.DefaultTileSize - drawSize) / 2;
            spriteBatch.Draw(boxTexture,
                new Rectangle((int)Position.X + offset, (int)Position.Y + offset, drawSize, drawSize),
                Color.White);
        }
    }
}
