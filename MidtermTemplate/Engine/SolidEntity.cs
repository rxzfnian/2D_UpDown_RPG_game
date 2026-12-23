using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Engine
{
    public class SolidEntity : ColliderEntity
    {
        public SolidEntity() : base() { }

        public SolidEntity(Texture2D texture, Vector2 position, Vector2 offset, Vector2 size, ColliderTag tag = ColliderTag.None)
            : base(texture, position, offset, size, tag)
        {
        }

        public override void Move(Vector2 movement)
        {
            if (movement == Vector2.Zero) return;

            if (movement.X != 0)
            {
                Position = new Vector2(Position.X + movement.X, Position.Y);
                if (Scene != null && (Scene.OverlapGridCheck(GetCollider()) || Scene.OverlapSolidCheck(this, GetCollider())))
                {
                    Position = new Vector2(Position.X - movement.X, Position.Y);
                }
            }

            if (movement.Y != 0)
            {
                Position = new Vector2(Position.X, Position.Y + movement.Y);
                if (Scene != null && (Scene.OverlapGridCheck(GetCollider()) || Scene.OverlapSolidCheck(this, GetCollider())))
                {
                    Position = new Vector2(Position.X, Position.Y - movement.Y);
                }
            }
        }
    }
}
