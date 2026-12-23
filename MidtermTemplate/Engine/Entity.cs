using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Engine
{
    public class Entity
    {
        public Vector2 Position { get; set; } = Vector2.Zero;
        public Texture2D Texture { get; set; }
        public Scene Scene { get; protected set; }
        public bool IsDead { get; set; } = false;

        public Entity() { }

        public Entity(Texture2D texture, Vector2 position = default)
        {
            Texture = texture;
            Position = position;
        }

        public virtual void SetScene(Scene targetScene)
        {
            Scene = targetScene;
        }

        public virtual void Move(Vector2 movement)
        {
            Position += movement;
        }

        public virtual void Update(GameTime gameTime) { }

        public virtual void Draw(SpriteBatch spriteBatch)
        {
            if (Texture != null)
            {
                spriteBatch.Draw(Texture, Position, Color.White);
            }
        }
    }
}
