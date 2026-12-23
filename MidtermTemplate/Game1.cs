using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace MidtermTemplate;

public class Game1 : Game
{
    public static Point ScreenSize = new(
        Engine.Grid.Columns * Engine.Grid.DefaultTileSize,
        Engine.Grid.Rows * Engine.Grid.DefaultTileSize);
    public static int GameWindowWidth => GameDisplay.WindowWidth;
    public static int GameWindowHeight => GameDisplay.WindowHeight;
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Main _main;
    private RenderTarget2D _logicalTarget;
    private static bool quitRequested;

    public static void RequestQuit() => quitRequested = true;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        GameDisplay.Apply(_graphics);
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _logicalTarget = new RenderTarget2D(
            GraphicsDevice, ScreenSize.X, ScreenSize.Y, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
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

            if (GameDisplay.ConsumePendingApply())
                GameDisplay.Apply(_graphics);
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_logicalTarget);
        GraphicsDevice.Clear(new Color(7, 24, 33));

        if (_main != null)
        {
            _main.Draw(_spriteBatch);
        }

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(new Color(7, 24, 33));
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_logicalTarget, GraphicsDevice.Viewport.Bounds, Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }
}
