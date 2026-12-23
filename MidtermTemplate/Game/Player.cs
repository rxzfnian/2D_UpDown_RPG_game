using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Engine;

namespace MidtermTemplate
{
    public class Player : SolidEntity
    {
        private const int FrameWidth = 32;
        private const int FrameHeight = 48;
        private const int FrameCropTop = 16;
        private const int FrameCropSize = 32;
        private const int WalkFrameCount = 4;
        private const float WalkFrameDuration = 0.14f;

        public float Speed { get; set; } = 14f;
        public int Sanity { get; private set; } = 100;
        public Vector2 FacingDirection { get; private set; } = new Vector2(1, 0);

        private float animationTimer;
        private int walkFrame;

        public Player(Vector2 pos)
            : base(AssetManager.Instance.GetTexture("Player"), pos, Vector2.Zero,
                new Vector2(32, 32), ColliderTag.Player)
        {
            ColliderSize = new Vector2(Engine.Grid.DefaultTileSize * 7f / 8f);
            ColliderOffset = new Vector2(Engine.Grid.DefaultTileSize / 16f);
        }

        public Rectangle GetTalkCollider()
        {
            Rectangle c = GetCollider();
            const int reach = 40;
            if (FacingDirection.Y < 0) return new Rectangle(c.X, c.Y - reach, c.Width, reach);
            if (FacingDirection.Y > 0) return new Rectangle(c.X, c.Bottom, c.Width, reach);
            if (FacingDirection.X < 0) return new Rectangle(c.X - reach, c.Y, reach, c.Height);
            return new Rectangle(c.Right, c.Y, reach, c.Height);
        }

        public override void Update(GameTime gameTime)
        {
            if (Services.DialogueSystem?.IsOpen == true ||
                Scene is GameLevelScene level &&
                level.IsSaveLoadMenuOpen)
            {
                ResetWalkAnimation();
                return;
            }

            HandleMovement(gameTime);
            HandleInteraction();
            HandleKill();
        }

        private void HandleMovement(GameTime gameTime)
        {
            Vector2 moveDir = Input.GetMovementVector();
            if (moveDir == Vector2.Zero)
            {
                ResetWalkAnimation();
                return;
            }

            FacingDirection = Math.Abs(moveDir.X) > Math.Abs(moveDir.Y)
                ? new Vector2(Math.Sign(moveDir.X), 0)
                : new Vector2(0, Math.Sign(moveDir.Y));
            Move(moveDir * Speed);

            animationTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (animationTimer >= WalkFrameDuration)
            {
                animationTimer -= WalkFrameDuration;
                walkFrame = (walkFrame + 1) % WalkFrameCount;
            }
        }

        private void ResetWalkAnimation()
        {
            animationTimer = 0f;
            walkFrame = 0;
        }

        private void HandleInteraction()
        {
            if (!Input.IsKeyPressed(InputEvent.Space) || Scene == null) return;

            if (Scene is GameLevelScene levelWithWeapon &&
                levelWithWeapon.TryPickUpNearbyWeapon(this))
                return;

            var interactables = Scene.GetEntitiesInArea(
                GetTalkCollider(), ColliderTag.Interactable);
            if (interactables.Count > 0 && Scene is GameLevelScene level)
            {
                if (interactables[0] is WeaponPickup weapon)
                    level.PickUpWeapon(weapon);
                else
                    level.BeginOwnCorpseInspection();
                return;
            }

            var targets = Scene.GetEntitiesInArea(GetTalkCollider(), ColliderTag.NPC);
            if (targets.Count > 0 && targets[0] is NPC npc)
                npc.TalkTo();
        }

        private void HandleKill()
        {
            if (Input.IsKeyPressed(InputEvent.Kill) && Scene is GameLevelScene level)
                level.KillCharacterInFront(this);
        }

        public void SetSanity(int value)
        {
            Sanity = Math.Clamp(value, 0, 100);
        }

        public void ResetForNewGame()
        {
            Sanity = 100;
            FacingDirection = new Vector2(1, 0);
            ResetWalkAnimation();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            int tileSize = Engine.Grid.DefaultTileSize;
            float alpha = Scene is GameLevelScene level ? level.GetPlayerAlpha() : 1f;
            Texture2D playerSheet = AssetManager.Instance.GetTexture("Player");
            int row = GetDirectionRow();
            Rectangle sourceRect = new Rectangle(
                walkFrame * FrameWidth,
                row * FrameHeight + FrameCropTop,
                FrameCropSize,
                FrameCropSize);

            spriteBatch.Draw(playerSheet,
                new Rectangle((int)Position.X, (int)Position.Y, tileSize, tileSize),
                sourceRect,
                Color.White * alpha);
        }

        private int GetDirectionRow()
        {
            if (FacingDirection.Y > 0) return 0; // Down
            if (FacingDirection.X < 0) return 1; // Left
            if (FacingDirection.X > 0) return 2; // Right
            return 3;                            // Up
        }
    }
}
