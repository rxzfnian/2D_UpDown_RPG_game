using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Engine
{
    public enum ColliderTag
    {
        None,
        Player,
        NPC,
        Interactable,
        Door,
        Obstacle,
        Bullet
    }

    public class ColliderEntity : Entity
    {
        public bool DebugDraw { get; set; } = false;
        public Vector2 ColliderOffset { get; set; } = Vector2.Zero;
        public Vector2 ColliderSize { get; set; } = new Vector2(32, 32);
        public ColliderTag Tag { get; set; } = ColliderTag.None;

        public ColliderEntity() : base() { }

        public ColliderEntity(Texture2D texture, Vector2 position, Vector2 offset, Vector2 size, ColliderTag tag = ColliderTag.None)
            : base(texture, position)
        {
            ColliderOffset = offset;
            ColliderSize = size;
            Tag = tag;
        }

        public virtual Rectangle GetCollider()
        {
            return new Rectangle(
                (int)(Position.X + ColliderOffset.X),
                (int)(Position.Y + ColliderOffset.Y),
                (int)ColliderSize.X,
                (int)ColliderSize.Y
            );
        }

        public bool Intersects(Rectangle other)
        {
            return GetCollider().Intersects(other);
        }

        public bool Intersects(ColliderEntity other)
        {
            if (other == null) return false;
            return GetCollider().Intersects(other.GetCollider());
        }

        public bool Contains(Vector2 point)
        {
            return GetCollider().Contains((int)point.X, (int)point.Y);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);

            if (DebugDraw && Scene.PixelTexture != null)
            {
                Rectangle box = GetCollider();
                spriteBatch.Draw(Scene.PixelTexture, box, Color.Red * 0.4f);
            }
        }
    }
}
