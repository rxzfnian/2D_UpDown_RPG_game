using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MidtermTemplate;

namespace Engine
{
    public class Scene
    {
        public static Texture2D PixelTexture { get; set; }

        protected List<Entity> entities = new();
        private List<Entity> toAdd = new();
        private List<Entity> toRemove = new();

        public Grid Grid { get; protected set; }
        //public Camera Camera { get; protected set; }
        public bool RequestedSceneChange { get; private set; }
        public string NextSceneName { get; private set; }
        //public bool UseCamera { get; set; } = false;

        private Dictionary<char, Func<Vector2, Entity>> spawnerMap = new();

        public Scene()
        {
            Grid = new Grid();
        }

        public virtual void Initialize(GraphicsDevice graphicsDevice)
        {
        }

        public virtual void OnEnter()
        {
        }

        public void RegisterSpawner(char c, Func<Vector2, Entity> spawner)
        {
            spawnerMap[c] = spawner;
        }

        public void LoadLevel(string fileName)
        {
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", fileName);
            if (!File.Exists(filePath))
            {
                filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", fileName);
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Level data file '{fileName}' was not found.", filePath);
            }

            string[] lines = File.ReadAllLines(filePath);
            if (lines.Length != Grid.Rows)
            {
                throw new FormatException(
                    $"Level '{fileName}' must contain exactly {Grid.Rows} rows; found {lines.Length}.");
            }

            for (int y = 0; y < lines.Length; y++)
            {
                string line = lines[y].TrimEnd('\r', '\n');
                if (line.Length != Grid.Columns)
                {
                    throw new FormatException(
                        $"Level '{fileName}' row {y + 1} must contain exactly {Grid.Columns} tiles; found {line.Length}.");
                }

                for (int x = 0; x < line.Length; x++)
                {
                    char c = line[x];
                    Point p = new Point(x, y);

                    if (Grid.HasTileDef(c))
                    {
                        Grid.SetTile(p, Grid.ConvertFromChar(c));
                    }
                    else
                    {
                        Grid.SetTile(p, Tile.Floor);
                    }

                    Vector2 pixelPos = Grid.GridToPixel(p);
                    if (spawnerMap.TryGetValue(c, out var spawner))
                    {
                        Entity e = spawner(pixelPos);
                        if (e != null)
                        {
                            AddEntity(e);
                        }
                    }
                }
            }
        }

        protected void ResetLevel()
        {
            entities.Clear();
            toAdd.Clear();
            toRemove.Clear();
            Grid = new Grid();
        }

        protected bool ContainsEntity(Entity entity)
        {
            return entities.Contains(entity) || toAdd.Contains(entity);
        }

        public void AddEntity(Entity entity)
        {
            entity.SetScene(this);
            toAdd.Add(entity);
        }

        public void RemoveEntity(Entity entity)
        {
            toRemove.Add(entity);
        }

        public void ChangeScene(string sceneName)
        {
            RequestedSceneChange = true;
            NextSceneName = sceneName;
        }

        public void ResetSceneChangeFlag()
        {
            RequestedSceneChange = false;
            NextSceneName = string.Empty;
        }

        public bool OverlapGridCheck(Rectangle rect)
        {
            Point topLeft = Grid.PixelToGrid(new Vector2(rect.Left, rect.Top));
            Point bottomRight = Grid.PixelToGrid(new Vector2(rect.Right - 1, rect.Bottom - 1));

            for (int y = topLeft.Y; y <= bottomRight.Y; y++)
            {
                for (int x = topLeft.X; x <= bottomRight.X; x++)
                {
                    if (Grid.IsWall(new Point(x, y)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool IsAreaEmpty(Rectangle area)
        {
            if (OverlapGridCheck(area))
                return false;

            return IsAreaEmptyIn(entities, area) && IsAreaEmptyIn(toAdd, area);
        }

        private static bool IsAreaEmptyIn(List<Entity> source, Rectangle area)
        {
            foreach (Entity entity in source)
            {
                if (entity is ColliderEntity collider && !collider.IsDead &&
                    collider.GetCollider().Intersects(area))
                    return false;
            }

            return true;
        }

        public bool OverlapSolidCheck(SolidEntity me, Rectangle rect)
        {
            foreach (var entity in entities)
            {
                if (entity is SolidEntity solid && solid != me && !solid.IsDead)
                {
                    if (solid.GetCollider().Intersects(rect))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        protected void CommitPendingEntities()
        {
            if (toAdd.Count > 0)
            {
                entities.AddRange(toAdd);
                toAdd.Clear();
            }
        }

        public List<ColliderEntity> GetEntitiesInArea(Rectangle area, ColliderTag tag = ColliderTag.None)
        {
            List<ColliderEntity> result = new();
            foreach (var entity in entities)
            {
                if (entity is ColliderEntity collider && !collider.IsDead)
                {
                    if (tag == ColliderTag.None || collider.Tag == tag)
                    {
                        if (collider.Intersects(area))
                        {
                            result.Add(collider);
                        }
                    }
                }
            }
            return result;
        }

        public List<ColliderEntity> GetEntitiesWithTag(ColliderTag tag)
        {
            List<ColliderEntity> result = new();
            foreach (var entity in entities)
            {
                if (entity is ColliderEntity collider && collider.Tag == tag && !collider.IsDead)
                {
                    result.Add(collider);
                }
            }
            return result;
        }


        public virtual void Update(GameTime gameTime)
        {
            CommitPendingEntities();

            for (int i = entities.Count - 1; i >= 0; i--)
            {
                if (entities[i].IsDead)
                {
                    entities.RemoveAt(i);
                }
            }

            if (toRemove.Count > 0)
            {
                foreach (var r in toRemove) entities.Remove(r);
                toRemove.Clear();
            }

            for (int i = 0; i < entities.Count; i++)
            {
                entities[i].Update(gameTime);
            }
        }

        public virtual void Draw(SpriteBatch spriteBatch)
        {
            Grid.Draw(spriteBatch);

            for (int i = 0; i < entities.Count; i++)
            {
                entities[i].Draw(spriteBatch);
            }
        }
    }
}
