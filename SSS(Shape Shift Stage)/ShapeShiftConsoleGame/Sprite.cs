using System;
using System.Collections.Generic;

namespace ShapeShiftConsoleGame
{
    public class Sprite
    {
        public List<string[]> Frames { get; }
        public double FrameDuration { get; set; }
        public ConsoleColor Color { get; set; }

        private double _timer;
        public int CurrentFrameIndex { get; private set; }

        // 콘솔 가로 2:1 비율 보정을 위해 문자열 길이의 절반을 논리 너비로 계산
        public int Width => Frames.Count > 0 && Frames[0].Length > 0 ? Frames[0][0].Length / 2 : 1;
        public int Height => Frames.Count > 0 ? Frames[0].Length : 1;

        public Sprite(List<string[]> frames, double frameDuration = 0.2, ConsoleColor color = ConsoleColor.White)
        {
            Frames = frames;
            FrameDuration = frameDuration;
            Color = color;
        }

        public void Update(double deltaTime)
        {
            if (Frames.Count <= 1) return;

            _timer += deltaTime;
            if (_timer >= FrameDuration)
            {
                _timer -= FrameDuration;
                CurrentFrameIndex = (CurrentFrameIndex + 1) % Frames.Count;
            }
        }

        public void Reset()
        {
            _timer = 0;
            CurrentFrameIndex = 0;
        }

        public void Render(ScreenBuffer buffer, int logicalX, int logicalY)
        {
            if (Frames.Count == 0) return;

            string[] frame = Frames[CurrentFrameIndex];
            for (int row = 0; row < frame.Length; row++)
            {
                string line = frame[row];
                for (int col = 0; col < line.Length; col += 2)
                {
                    string cell = (col + 1 < line.Length) ? line.Substring(col, 2) : line[col] + " ";
                    if (cell != "  ")
                    {
                        buffer.DrawCell(logicalX + (col / 2), logicalY + row, cell, Color);
                    }
                }
            }
        }
    }
}
