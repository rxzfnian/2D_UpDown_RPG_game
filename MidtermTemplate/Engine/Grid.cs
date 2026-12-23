using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Engine
{
    public enum Tile
    {
        None,
        Wall,
        Floor,
        Water,
        Path,
        CaveFloor,
        Grass2,
        Grass3,
        Grass4,
        StoneRoad,
        Bridge,
        Tree,
        RiverBank,
        RiverFoam,
        Bedside
    }

    public enum GridFloorStyle
    {
        None,
        Grass,
        HomeWood,
        StoneFloor,
        Cave
    }

    public class Grid
    {
        public const int Columns = 16;
        public const int Rows = 11;
        public const int DefaultTileSize = 64;

        public int TileSize { get; set; } = DefaultTileSize;
        public int PixelWidth => Columns * TileSize;
        public int PixelHeight => Rows * TileSize;
        public GridFloorStyle FloorStyle { get; set; }
        public bool RenderTerrain => FloorStyle != GridFloorStyle.None;
        private Dictionary<Point, Tile> tiles = new();
        private readonly List<GridOverlay> overlays = new();

        private readonly struct GridOverlay
        {
            public string TextureName { get; }
            public Rectangle Destination { get; }
            public float Rotation { get; }

            public GridOverlay(string textureName, Rectangle destination, float rotation)
            {
                TextureName = textureName;
                Destination = destination;
                Rotation = rotation;
            }
        }

        private Dictionary<Tile, char> tileChar = new()
        {
            { Tile.Wall, '#' },
            { Tile.Floor, '.' },
            { Tile.Water, '~' },
            { Tile.Path, '+' },
            { Tile.CaveFloor, '=' },
            { Tile.Grass2, 'g' },
            { Tile.Grass3, 'h' },
            { Tile.Grass4, 'j' },
            { Tile.StoneRoad, 'r' },
            { Tile.Bridge, 'B' },
            { Tile.Tree, 'T' },
            { Tile.RiverBank, 'u' },
            { Tile.RiverFoam, 'v' },
            { Tile.Bedside, 's' }
        };

        private static readonly string[] StoneRoadTextures =
        {
            "road1", "road1", "road1", "road1",
            "road2", "road3", "road4", "road5"
        };

        public bool HasTileDef(char c) => tileChar.ContainsValue(c);

        public Tile ConvertFromChar(char c)
        {
            foreach (var pair in tileChar)
            {
                if (pair.Value == c) return pair.Key;
            }
            return Tile.None;
        }

        public void SetTile(Point p, Tile t)
        {
            tiles[p] = t;
        }

        public Tile GetTile(Point p)
        {
            if (tiles.TryGetValue(p, out Tile t))
            {
                return t;
            }
            return Tile.None;
        }

        public bool IsWall(Point gridCoord)
        {
            Tile tile = GetTile(gridCoord);
            return tile == Tile.Wall ||
                   tile == Tile.Water ||
                   tile == Tile.RiverBank ||
                   tile == Tile.RiverFoam ||
                   tile == Tile.Tree ||
                   tile == Tile.Bedside;
        }

        public Vector2 GridToPixel(Point p)
        {
            return new Vector2(p.X * TileSize, p.Y * TileSize);
        }

        public Point PixelToGrid(Vector2 pos)
        {
            return new Point(
                (int)Math.Floor(pos.X / TileSize),
                (int)Math.Floor(pos.Y / TileSize)
            );
        }

        public void AddOverlay(string textureName, Rectangle destination, float rotation = 0f)
        {
            overlays.Add(new GridOverlay(textureName, destination, rotation));
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (!RenderTerrain || MidtermTemplate.AssetManager.Instance == null)
                return;

            var assets = MidtermTemplate.AssetManager.Instance;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    Point coord = new Point(x, y);
                    Tile tile = GetTile(coord);
                    Rectangle dest = new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize);

                    string textureName = GetTileTextureName(tile, x, y);
                    if (tile == Tile.Tree)
                    {
                        spriteBatch.Draw(assets.GetTexture("grass1"), dest, Color.White);
                    }
                    else if (tile == Tile.Bedside)
                    {
                        spriteBatch.Draw(assets.GetTexture(GetDefaultFloorTexture(x, y)), dest, Color.White);
                    }

                    if (!string.IsNullOrEmpty(textureName))
                    {
                        spriteBatch.Draw(assets.GetTexture(textureName), dest, Color.White);
                    }
                    else if (tile == Tile.Wall)
                    {
                        spriteBatch.Draw(assets.Pixel, dest, new Color(7, 24, 33));
                    }
                }
            }

            foreach (GridOverlay overlay in overlays)
            {
                Texture2D texture = assets.GetTexture(overlay.TextureName);
                Vector2 origin = new Vector2(texture.Width / 2f, texture.Height / 2f);
                spriteBatch.Draw(
                    texture,
                    overlay.Destination,
                    null,
                    Color.White,
                    overlay.Rotation,
                    origin,
                    SpriteEffects.None,
                    0f);
            }
        }

        private string GetTileTextureName(Tile tile, int x, int y)
        {
            switch (tile)
            {
                case Tile.Floor:
                    return GetDefaultFloorTexture(x, y);
                case Tile.Grass2:
                    return "grass2";
                case Tile.Grass3:
                    return "grass3";
                case Tile.Grass4:
                    return "grass4";
                case Tile.Path:
                    return "road";
                case Tile.StoneRoad:
                    return GetStoneRoadTexture(x, y);
                case Tile.Bridge:
                    return "bridge";
                case Tile.Tree:
                    return "tree";
                case Tile.Water:
                    return ((x + y) & 1) == 0 ? "river" : "river2";
                case Tile.RiverBank:
                    return "river3";
                case Tile.RiverFoam:
                    return "river4";
                case Tile.Bedside:
                    return "bedside";
                default:
                    return null;
            }
        }

        private string GetDefaultFloorTexture(int x, int y)
        {
            switch (FloorStyle)
            {
                case GridFloorStyle.HomeWood:
                    return ((x + y) & 1) == 0 ? "homeground1" : "homeground2";
                case GridFloorStyle.StoneFloor:
                    return GetStoneRoadTexture(x, y);
                case GridFloorStyle.Cave:
                    return "road";
                default:
                    return "grass1";
            }
        }

        private static string GetStoneRoadTexture(int x, int y)
        {
            int hash = Math.Abs((x * 73856093) ^ (y * 19349663));
            return StoneRoadTextures[hash % StoneRoadTextures.Length];
        }
    }
}
