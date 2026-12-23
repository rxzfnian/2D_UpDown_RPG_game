using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public abstract class NPC : SolidEntity
    {
        public string DialogueId { get; }
        public string TextureName { get; }

        public NPC(Vector2 position, string textureName, string dialogueId)
            : base(AssetManager.Instance.GetTexture(textureName), position,
                Vector2.Zero, new Vector2(32, 32), ColliderTag.NPC)
        {
            TextureName = textureName;
            DialogueId = dialogueId;
            ColliderSize = new Vector2(Engine.Grid.DefaultTileSize * 7f / 8f);
            ColliderOffset = new Vector2(Engine.Grid.DefaultTileSize / 16f);
        }

        public void TalkTo()
        {
            Services.DialogueSystem?.StartDialogue(DialogueId);
        }

        public virtual void Kill() => IsDead = true;

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (Texture == null)
                return;

            int tileSize = Engine.Grid.DefaultTileSize;
            spriteBatch.Draw(Texture,
                new Rectangle((int)Position.X, (int)Position.Y, tileSize, tileSize),
                Color.White);
        }
    }
}
