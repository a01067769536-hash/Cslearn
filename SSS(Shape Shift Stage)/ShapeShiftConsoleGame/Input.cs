using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ShapeShiftConsoleGame
{
    public static class Input
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static readonly HashSet<ConsoleKey> _prevKeys = new();
        private static readonly HashSet<ConsoleKey> _currKeys = new();

        private static readonly ConsoleKey[] _trackedKeys =
        {
            ConsoleKey.LeftArrow, ConsoleKey.RightArrow, ConsoleKey.UpArrow, ConsoleKey.DownArrow,
            ConsoleKey.A, ConsoleKey.D, ConsoleKey.W, ConsoleKey.S,
            ConsoleKey.D1, ConsoleKey.D2, ConsoleKey.D3,
            ConsoleKey.R, ConsoleKey.Spacebar, ConsoleKey.Enter, ConsoleKey.Escape
        };

        public static void Update()
        {
            _prevKeys.Clear();
            foreach (var key in _trackedKeys)
            {
                if (_currKeys.Contains(key))
                    _prevKeys.Add(key);
            }

            _currKeys.Clear();
            foreach (var key in _trackedKeys)
            {
                if ((GetAsyncKeyState((int)key) & 0x8000) != 0)
                    _currKeys.Add(key);
            }
        }

        public static bool IsKeyHeld(ConsoleKey key) => _currKeys.Contains(key);

        public static bool IsKeyDown(ConsoleKey key) => _currKeys.Contains(key) && !_prevKeys.Contains(key);

        public static bool IsKeyUp(ConsoleKey key) => !_currKeys.Contains(key) && _prevKeys.Contains(key);
    }
}
