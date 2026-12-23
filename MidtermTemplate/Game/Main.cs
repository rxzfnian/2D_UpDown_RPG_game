using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public class Main
    {
        private Dictionary<string, Scene> scenes = new();
        private Scene currentScene;
        private GraphicsDevice graphicsDevice;

        public Main(ContentManager content, GraphicsDevice device)
        {
            this.graphicsDevice = device;

            new AssetManager(content, device);
            new DialogueSystem();
            //A3
            RegisterScene("menu", new MenuScene());
            RegisterScene("level4", new GameLevelScene());

            SetScene("menu");
        }

        public void RegisterScene(string name, Scene scene)
        {
            scene.Initialize(graphicsDevice);
            scenes[name] = scene;
        }

        public void SetScene(string name)
        {
            if (scenes.TryGetValue(name, out var scene))
            {
                currentScene = scene;
                currentScene.OnEnter();
            }
        }

        public void Update(GameTime gameTime)
        {
            Input.Update();
            if (Input.IsKeyPressed(InputEvent.IncreaseSize))
                GameDisplay.ChangeScale(1);
            else if (Input.IsKeyPressed(InputEvent.DecreaseSize))
                GameDisplay.ChangeScale(-1);

            if (currentScene is GameLevelScene clockedLevel && !clockedLevel.IsGameOver &&
                !clockedLevel.IsSaveLoadMenuOpen && Services.DialogueSystem?.IsOpen != true)
            {
                clockedLevel.UpdateWorldClock(gameTime);
            }

            bool dialogueWasOpen = Services.DialogueSystem?.IsOpen == true;
            Services.DialogueSystem?.Update(gameTime);
            if (dialogueWasOpen)
            {
                return;
            }

            if (currentScene != null)
            {
                currentScene.Update(gameTime);

                if (currentScene.RequestedSceneChange)
                {
                    string target = currentScene.NextSceneName;
                    currentScene.ResetSceneChangeFlag();
                    SetScene(target);
                }
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (currentScene != null)
            {
                bool gameOver = currentScene is GameLevelScene gameLevelScene && gameLevelScene.IsGameOver;
                if (currentScene is GameLevelScene transitioningScene && !gameOver)
                {
                    transitioningScene.PrepareScreenTransition(spriteBatch);
                }

                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                currentScene.Draw(spriteBatch);
                spriteBatch.End();

                if (currentScene is GameLevelScene levelScene && !levelScene.IsGameOver)
                {
                    spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                    levelScene.DrawStatus(spriteBatch);
                    Services.DialogueSystem?.Draw(spriteBatch);
                    spriteBatch.End();
                    return;
                }

                if (gameOver)
                {
                    return;
                }
            }

            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            Services.DialogueSystem?.Draw(spriteBatch);
            spriteBatch.End();
        }
    }
}
