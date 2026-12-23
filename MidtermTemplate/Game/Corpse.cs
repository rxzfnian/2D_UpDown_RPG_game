using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public class Corpse : SolidEntity
    {
        public Corpse(Vector2 position)
            : base(AssetManager.Instance.GetTexture("bed"), position,
                Vector2.Zero, new Vector2(32, 32), ColliderTag.Interactable)
        {
            ColliderSize = new Vector2(Engine.Grid.DefaultTileSize, Engine.Grid.DefaultTileSize * 2);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Texture2D bedTexture = AssetManager.Instance?.GetTexture("bed") ?? Texture;
            if (bedTexture == null)
                return;

            spriteBatch.Draw(bedTexture, GetCollider(), Color.White);
        }
    }
}
