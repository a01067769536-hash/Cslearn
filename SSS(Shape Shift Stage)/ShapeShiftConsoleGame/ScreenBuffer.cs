using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ShapeShiftConsoleGame
{
    /// <summary>
    /// Win32 API 이중 스크린 버퍼(Double Buffering)로 화면 깜빡임을 제거하고,
    /// 논리 좌표 1칸을 콘솔 가로 2칸(2:1 비율)에 매핑하여 정사각형 비율을 유지합니다.
    /// </summary>
    public class ScreenBuffer
    {
        public int LogicalWidth { get; }
        public int LogicalHeight { get; }

        public int OffsetX { get; set; } = 0;
        public int OffsetY { get; set; } = 0;

        private readonly string[,] _backBuffer;
        private readonly ConsoleColor[,] _backColors;

        private readonly IntPtr[] _screenBuffers = new IntPtr[2];
        private int _activeBufferIndex = 0;
        private readonly bool _useWin32DoubleBuffer;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateConsoleScreenBuffer(
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwFlags,
            IntPtr lpScreenBufferData);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleActiveScreenBuffer(IntPtr hConsoleOutput);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool WriteConsoleOutputCharacterW(
            IntPtr hConsoleOutput,
            string lpCharacter,
            uint nLength,
            COORD dwWriteCoord,
            out uint lpNumberOfCharsWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteConsoleOutputAttribute(
            IntPtr hConsoleOutput,
            ushort[] lpAttribute,
            uint nLength,
            COORD dwWriteCoord,
            out uint lpNumberOfAttrsWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleCursorInfo(IntPtr hConsoleOutput, ref CONSOLE_CURSOR_INFO lpConsoleCursorInfo);

        [StructLayout(LayoutKind.Sequential)]
        private struct COORD
        {
            public short X;
            public short Y;
            public COORD(short x, short y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CONSOLE_CURSOR_INFO
        {
            public uint dwSize;
            public bool bVisible;
        }

        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint CONSOLE_TEXTMODE_BUFFER = 1;

        public ScreenBuffer(int logicalWidth, int logicalHeight)
        {
            LogicalWidth = logicalWidth;
            LogicalHeight = logicalHeight;

            _backBuffer = new string[logicalHeight, logicalWidth];
            _backColors = new ConsoleColor[logicalHeight, logicalWidth];

            Console.OutputEncoding = Encoding.UTF8;
            Console.CursorVisible = false;

            try
            {
                // 콘솔 글자 가로:세로 비율(약 1:2)을 맞추기 위해 실제 콘솔 가로 크기를 LogicalWidth * 2로 설정
                int winW = logicalWidth * 2 + 2;
                int winH = logicalHeight + 2;
                if (OperatingSystem.IsWindows())
                {
                    Console.SetWindowSize(Math.Min(winW, Console.LargestWindowWidth), Math.Min(winH, Console.LargestWindowHeight));
                    Console.SetBufferSize(Math.Max(winW, Console.WindowWidth), Math.Max(winH, Console.WindowHeight));
                }
            }
            catch { }

            if (OperatingSystem.IsWindows())
            {
                try
                {
                    _screenBuffers[0] = CreateConsoleScreenBuffer(
                        GENERIC_READ | GENERIC_WRITE,
                        FILE_SHARE_READ | FILE_SHARE_WRITE,
                        IntPtr.Zero,
                        CONSOLE_TEXTMODE_BUFFER,
                        IntPtr.Zero);

                    _screenBuffers[1] = CreateConsoleScreenBuffer(
                        GENERIC_READ | GENERIC_WRITE,
                        FILE_SHARE_READ | FILE_SHARE_WRITE,
                        IntPtr.Zero,
                        CONSOLE_TEXTMODE_BUFFER,
                        IntPtr.Zero);

                    if (_screenBuffers[0] != IntPtr.Zero && _screenBuffers[0] != new IntPtr(-1) &&
                        _screenBuffers[1] != IntPtr.Zero && _screenBuffers[1] != new IntPtr(-1))
                    {
                        var cursorInfo = new CONSOLE_CURSOR_INFO { dwSize = 1, bVisible = false };
                        SetConsoleCursorInfo(_screenBuffers[0], ref cursorInfo);
                        SetConsoleCursorInfo(_screenBuffers[1], ref cursorInfo);
                        _useWin32DoubleBuffer = true;
                    }
                }
                catch
                {
                    _useWin32DoubleBuffer = false;
                }
            }

            Clear();
        }

        public void Clear(string cell = "  ", ConsoleColor color = ConsoleColor.Gray)
        {
            for (int y = 0; y < LogicalHeight; y++)
            {
                for (int x = 0; x < LogicalWidth; x++)
                {
                    _backBuffer[y, x] = cell;
                    _backColors[y, x] = color;
                }
            }
        }

        // 논리 좌표 (x, y) 1칸에 가로 2글자 문자열을 배치하여 콘솔 2:1 비율 보정
        public void DrawCell(int x, int y, string twoCharCell, ConsoleColor color = ConsoleColor.White, bool applyShake = true)
        {
            int drawX = applyShake ? x + OffsetX : x;
            int drawY = applyShake ? y + OffsetY : y;

            if (drawX < 0 || drawX >= LogicalWidth || drawY < 0 || drawY >= LogicalHeight) return;

            if (twoCharCell.Length == 1)
                twoCharCell += " ";
            else if (twoCharCell.Length > 2)
                twoCharCell = twoCharCell.Substring(0, 2);

            _backBuffer[drawY, drawX] = twoCharCell;
            _backColors[drawY, drawX] = color;
        }

        public void DrawText(int startX, int y, string text, ConsoleColor color = ConsoleColor.White, bool applyShake = false)
        {
            int drawY = applyShake ? y + OffsetY : y;
            if (drawY < 0 || drawY >= LogicalHeight) return;

            int cellX = applyShake ? startX + OffsetX : startX;
            for (int i = 0; i < text.Length; i += 2)
            {
                if (cellX >= LogicalWidth) break;
                string chunk = (i + 1 < text.Length) ? text.Substring(i, 2) : text[i] + " ";
                DrawCell(cellX, y, chunk, color, applyShake);
                cellX++;
            }
        }

        public void Present()
        {
            if (_useWin32DoubleBuffer)
            {
                int nextBufferIndex = 1 - _activeBufferIndex;
                IntPtr targetBuffer = _screenBuffers[nextBufferIndex];

                int charWidth = LogicalWidth * 2;
                char[] rowChars = new char[charWidth];
                ushort[] rowAttrs = new ushort[charWidth];

                for (int y = 0; y < LogicalHeight; y++)
                {
                    for (int x = 0; x < LogicalWidth; x++)
                    {
                        string cell = _backBuffer[y, x];
                        ushort attr = (ushort)_backColors[y, x];

                        rowChars[x * 2] = cell[0];
                        rowChars[x * 2 + 1] = cell[1];
                        rowAttrs[x * 2] = attr;
                        rowAttrs[x * 2 + 1] = attr;
                    }

                    COORD coord = new COORD(0, (short)y);
                    string lineStr = new string(rowChars);
                    WriteConsoleOutputCharacterW(targetBuffer, lineStr, (uint)charWidth, coord, out _);
                    WriteConsoleOutputAttribute(targetBuffer, rowAttrs, (uint)charWidth, coord, out _);
                }

                SetConsoleActiveScreenBuffer(targetBuffer);
                _activeBufferIndex = nextBufferIndex;
            }
            else
            {
                ConsoleColor currentColor = Console.ForegroundColor;
                for (int y = 0; y < LogicalHeight; y++)
                {
                    Console.SetCursorPosition(0, y);
                    for (int x = 0; x < LogicalWidth; x++)
                    {
                        if (currentColor != _backColors[y, x])
                        {
                            currentColor = _backColors[y, x];
                            Console.ForegroundColor = currentColor;
                        }
                        Console.Write(_backBuffer[y, x]);
                    }
                }
            }
        }
    }
}
