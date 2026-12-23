using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.IO;

namespace MidtermTemplate;

public class Game1 : Game
{
    public static Point ScreenSize = new(
        Engine.Grid.Columns * Engine.Grid.DefaultTileSize,
        Engine.Grid.Rows * Engine.Grid.DefaultTileSize);
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Main _main;
    private static bool quitRequested;

    public static void RequestQuit() => quitRequested = true;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        _graphics.PreferredBackBufferWidth = ScreenSize.X;
        _graphics.PreferredBackBufferHeight = ScreenSize.Y;
        _graphics.ApplyChanges();
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _main = new Main(Content, GraphicsDevice);
    }

    protected override void Update(GameTime gameTime)
    {
        if (quitRequested || GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            Exit();
        }

        if (_main != null)
        {
            _main.Update(gameTime);
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(7, 24, 33));

        if (_main != null)
        {
            _main.Draw(_spriteBatch);
        }

        base.Draw(gameTime);
    }
}
