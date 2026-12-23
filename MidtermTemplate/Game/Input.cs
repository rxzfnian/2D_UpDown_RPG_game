using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace MidtermTemplate
{
    //C6
    public enum InputEvent
    {
        Up,
        Down,
        Left,
        Right,
        Enter,
        Space,
        Kill,
        Tab,
        Escape
    }

    public enum MouseButton
    {
        Left,
        Right,
        Middle
    }

    public static class Input
    {
        private static KeyboardState currentKeyboard, previousKeyboard;
        private static MouseState currentMouse, previousMouse;

        private static Dictionary<InputEvent, List<Keys>> inputEventKeys = new()
        {
            { InputEvent.Up, new List<Keys> { Keys.W, Keys.Up } },
            { InputEvent.Down, new List<Keys> { Keys.S, Keys.Down } },
            { InputEvent.Left, new List<Keys> { Keys.A, Keys.Left } },
            { InputEvent.Right, new List<Keys> { Keys.D, Keys.Right } },
            { InputEvent.Enter, new List<Keys> { Keys.Enter } },
            { InputEvent.Space, new List<Keys> { Keys.Space } },
            { InputEvent.Kill, new List<Keys> { Keys.K } },
            { InputEvent.Tab, new List<Keys> { Keys.Tab } },
            { InputEvent.Escape, new List<Keys> { Keys.Escape } }
        };

        public static Vector2 MousePosition => new Vector2(currentMouse.X, currentMouse.Y);

        public static void Update()
        {
            previousKeyboard = currentKeyboard;
            currentKeyboard = Keyboard.GetState();

            previousMouse = currentMouse;
            currentMouse = Mouse.GetState();
        }

        public static bool IsKeyPressed(InputEvent e)
        {
            if (!inputEventKeys.ContainsKey(e)) return false;
            foreach (var key in inputEventKeys[e])
            {
                if (currentKeyboard.IsKeyDown(key) && previousKeyboard.IsKeyUp(key))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsKeyHeld(InputEvent e)
        {
            if (!inputEventKeys.ContainsKey(e)) return false;
            foreach (var key in inputEventKeys[e])
            {
                if (currentKeyboard.IsKeyDown(key))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsMouseButtonPressed(MouseButton btn)
        {
            return btn switch
            {
                MouseButton.Left => currentMouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released,
                MouseButton.Right => currentMouse.RightButton == ButtonState.Pressed && previousMouse.RightButton == ButtonState.Released,
                MouseButton.Middle => currentMouse.MiddleButton == ButtonState.Pressed && previousMouse.MiddleButton == ButtonState.Released,
                _ => false
            };
        }

        public static bool IsMouseButtonHeld(MouseButton btn)
        {
            return btn switch
            {
                MouseButton.Left => currentMouse.LeftButton == ButtonState.Pressed,
                MouseButton.Right => currentMouse.RightButton == ButtonState.Pressed,
                MouseButton.Middle => currentMouse.MiddleButton == ButtonState.Pressed,
                _ => false
            };
        }

        public static Vector2 GetMovementVector()
        {
            Vector2 dir = Vector2.Zero;
            if (IsKeyHeld(InputEvent.Up)) dir.Y -= 1;
            if (IsKeyHeld(InputEvent.Down)) dir.Y += 1;
            if (IsKeyHeld(InputEvent.Left)) dir.X -= 1;
            if (IsKeyHeld(InputEvent.Right)) dir.X += 1;

            if (dir != Vector2.Zero)
            {
                dir.Normalize();
            }
            return dir;
        }
    }
}
