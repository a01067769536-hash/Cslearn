using System;
using System.Collections.Generic;

namespace ShapeShiftConsoleGame
{
    public enum PlayerShape
    {
        Square = 1,   // 네모: 경사로에서 느리지만 정밀한 제동과 안정성
        Triangle = 2, // 세모: 오르막길(//)을 빠르게 돌파하고 가장 높이 점프
        Circle = 3    // 동그라미: 오르막 등반 불가, 내리막(\\)에서 초고속 가속
    }

    public class Player
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public bool IsGrounded { get; set; }

        public PlayerShape CurrentShape { get; private set; } = PlayerShape.Square;
        private readonly Dictionary<PlayerShape, Sprite> _sprites = new();

        public Sprite ActiveSprite => _sprites[CurrentShape];
        public int Width => ActiveSprite.Width;
        public int Height => ActiveSprite.Height;

        private const double Gravity = 42.0;
        private const double MoveAccel = 55.0;
        private const double MaxSpeedNormal = 16.0;
        private const double MaxSpeedBoost = 28.0;

        private double _coyoteTimer = 0;
        private double _jumpBufferTimer = 0;
        private bool _isJumping = false;
        private double _trailTimer = 0;

        // 게임 주스(연출) 이벤트 콜백
        public Action<double, double, ConsoleColor>? OnShapeChanged;
        public Action<double, double>? OnJumped;
        public Action<double, double, double>? OnLanded;
        public Action<double, double, ConsoleColor>? OnSpeedTrail;

        public Player(double startX, double startY)
        {
            InitSprites();
            Reset(startX, startY);
        }

        private void InitSprites()
        {
            // 이스케이프 문자(\\)를 사용하여 역슬래시 표현
            var squareFrames = new List<string[]>
            {
                new[]
                {
                    "+--+",
                    "|[]|"
                },
                new[]
                {
                    "+==+",
                    "|{}|"
                }
            };
            _sprites[PlayerShape.Square] = new Sprite(squareFrames, 0.25, ConsoleColor.Cyan);

            var triangleFrames = new List<string[]>
            {
                new[]
                {
                    "  /\\  ",
                    " /__\\ "
                },
                new[]
                {
                    "  /\\  ",
                    " /==\\ "
                },
                new[]
                {
                    " <\\/> ",
                    "  \\/  "
                }
            };
            _sprites[PlayerShape.Triangle] = new Sprite(triangleFrames, 0.18, ConsoleColor.Yellow);

            var circleFrames = new List<string[]>
            {
                new[]
                {
                    " /\\ ",
                    " \\/ "
                },
                new[]
                {
                    " (|)",
                    " (|)"
                },
                new[]
                {
                    " (-)",
                    " (-)"
                }
            };
            _sprites[PlayerShape.Circle] = new Sprite(circleFrames, 0.12, ConsoleColor.Green);
        }

        public void Reset(double x, double y)
        {
            X = x;
            Y = y;
            Vx = 0;
            Vy = 0;
            IsGrounded = false;
            _coyoteTimer = 0;
            _jumpBufferTimer = 0;
            _isJumping = false;
            _trailTimer = 0;
            ChangeShape(PlayerShape.Square, null, triggerEffect: false);
        }

        public void ChangeShape(PlayerShape newShape, Stage? stage = null, bool triggerEffect = true)
        {
            if (CurrentShape == newShape) return;

            int oldHeight = Height;
            int oldWidth = Width;

            CurrentShape = newShape;
            ActiveSprite.Reset();

            Y += (oldHeight - Height);
            X += (oldWidth - Width) / 2.0;

            if (stage != null && stage.CheckCollision((int)Math.Round(X), (int)Math.Round(Y), Width, Height))
            {
                Y -= 1;
            }

            if (triggerEffect)
            {
                OnShapeChanged?.Invoke(X + Width / 2.0, Y + Height / 2.0, ActiveSprite.Color);
            }
        }

        public void Update(double dt, Stage stage)
        {
            if (Input.IsKeyDown(ConsoleKey.D1)) ChangeShape(PlayerShape.Square, stage);
            if (Input.IsKeyDown(ConsoleKey.D2)) ChangeShape(PlayerShape.Triangle, stage);
            if (Input.IsKeyDown(ConsoleKey.D3)) ChangeShape(PlayerShape.Circle, stage);

            double inputDir = 0;
            if (Input.IsKeyHeld(ConsoleKey.A) || Input.IsKeyHeld(ConsoleKey.LeftArrow)) inputDir -= 1;
            if (Input.IsKeyHeld(ConsoleKey.D) || Input.IsKeyHeld(ConsoleKey.RightArrow)) inputDir += 1;

            int px = (int)Math.Round(X);
            int py = (int)Math.Round(Y);

            bool onGroundNow = IsGrounded || (Vy >= 0 && stage.CheckCollision(px, py + 1, Width, Height));
            if (onGroundNow)
            {
                _coyoteTimer = 0.12;
                _isJumping = false;
            }
            else
            {
                _coyoteTimer -= dt;
            }

            bool jumpPressed = Input.IsKeyDown(ConsoleKey.Spacebar) || Input.IsKeyDown(ConsoleKey.W) || Input.IsKeyDown(ConsoleKey.UpArrow);
            bool jumpReleased = Input.IsKeyUp(ConsoleKey.Spacebar) || Input.IsKeyUp(ConsoleKey.W) || Input.IsKeyUp(ConsoleKey.UpArrow);

            if (jumpPressed)
                _jumpBufferTimer = 0.12;
            else
                _jumpBufferTimer -= dt;

            char slopeType = stage.GetSlopeType(px, py, Width, Height);
            bool onUphill = (slopeType == '/');
            bool onDownhill = (slopeType == '\\');

            double friction = CurrentShape switch
            {
                PlayerShape.Square => 32.0,
                PlayerShape.Triangle => 24.0,
                PlayerShape.Circle => 4.0,
                _ => 20.0
            };

            if (inputDir != 0)
            {
                Vx += inputDir * MoveAccel * dt;
            }
            else
            {
                if (Math.Abs(Vx) <= friction * dt)
                    Vx = 0;
                else
                    Vx -= Math.Sign(Vx) * friction * dt;
            }

            if ((Input.IsKeyUp(ConsoleKey.A) || Input.IsKeyUp(ConsoleKey.D) ||
                 Input.IsKeyUp(ConsoleKey.LeftArrow) || Input.IsKeyUp(ConsoleKey.RightArrow)) &&
                CurrentShape != PlayerShape.Circle)
            {
                Vx *= 0.25;
            }

            if (_jumpBufferTimer > 0 && _coyoteTimer > 0)
            {
                if (CurrentShape == PlayerShape.Circle && onUphill)
                {
                    Vy = -11.0;
                }
                else
                {
                    Vy = CurrentShape switch
                    {
                        PlayerShape.Triangle => -23.0,
                        PlayerShape.Square => -20.5,
                        PlayerShape.Circle => -19.0,
                        _ => -20.0
                    };
                }

                IsGrounded = false;
                _isJumping = true;
                _coyoteTimer = 0;
                _jumpBufferTimer = 0;

                OnJumped?.Invoke(X + Width / 2.0, Y + Height);
            }

            if (jumpReleased && _isJumping && Vy < -10.0)
            {
                Vy *= 0.65;
                _isJumping = false;
            }

            Vy += Gravity * dt;

            double maxVx = MaxSpeedNormal;

            if (onUphill)
            {
                switch (CurrentShape)
                {
                    case PlayerShape.Circle:
                        if (Vx > 0) Vx = 0;
                        Vx -= 18.0 * dt;
                        maxVx = 6.0;
                        break;
                    case PlayerShape.Square:
                        maxVx = 6.5;
                        break;
                    case PlayerShape.Triangle:
                        if (inputDir > 0) Vx += 28.0 * dt;
                        maxVx = 22.0;
                        break;
                }
            }
            else if (onDownhill)
            {
                switch (CurrentShape)
                {
                    case PlayerShape.Circle:
                        Vx += 32.0 * dt;
                        Vy += 15.0 * dt;
                        maxVx = MaxSpeedBoost;
                        break;
                    case PlayerShape.Square:
                        maxVx = 6.5;
                        break;
                    case PlayerShape.Triangle:
                        maxVx = 8.0;
                        break;
                }
            }

            Vx = Math.Clamp(Vx, -maxVx, maxVx);
            Vy = Math.Clamp(Vy, -36.0, 44.0);

            bool wasGrounded = IsGrounded;
            double impactVy = Vy;

            MoveAndCollide(dt, stage, onUphill);

            if (!wasGrounded && IsGrounded && impactVy > 12.0)
            {
                OnLanded?.Invoke(X + Width / 2.0, Y + Height, impactVy);
            }

            if (Math.Abs(Vx) > 18.0)
            {
                _trailTimer += dt;
                if (_trailTimer >= 0.04)
                {
                    _trailTimer = 0;
                    OnSpeedTrail?.Invoke(X + Width / 2.0, Y + Height / 2.0, ActiveSprite.Color);
                }
            }

            if (CurrentShape == PlayerShape.Triangle)
            {
                ActiveSprite.FrameDuration = (onUphill && Math.Abs(Vx) > 2.0) ? 0.06 : 0.22;
            }
            else if (CurrentShape == PlayerShape.Circle)
            {
                ActiveSprite.FrameDuration = Math.Abs(Vx) > 1.0 ? Math.Max(0.04, 0.25 / Math.Abs(Vx)) : 0.3;
            }
            ActiveSprite.Update(dt);
        }

        private void MoveAndCollide(double dt, Stage stage, bool onUphill)
        {
            double nextX = X + Vx * dt;
            int targetX = (int)Math.Round(nextX);
            int currY = (int)Math.Round(Y);

            if (!stage.CheckCollision(targetX, currY, Width, Height))
            {
                X = nextX;
            }
            else
            {
                bool canClimbStep = !stage.CheckCollision(targetX, currY - 1, Width, Height);

                if (canClimbStep && !(CurrentShape == PlayerShape.Circle && stage.IsUphillAhead(targetX, currY, Width, Height)))
                {
                    X = nextX;
                    Y -= 1;
                }
                else
                {
                    int step = Math.Sign(Vx);
                    int testX = (int)Math.Round(X);
                    while (step != 0 && !stage.CheckCollision(testX + step, currY, Width, Height))
                    {
                        testX += step;
                    }
                    X = testX;
                    Vx = 0;
                }
            }

            double nextY = Y + Vy * dt;
            int finalX = (int)Math.Round(X);
            int targetY = (int)Math.Round(nextY);

            if (!stage.CheckCollision(finalX, targetY, Width, Height))
            {
                Y = nextY;
                IsGrounded = (Vy >= 0 && stage.CheckCollision(finalX, (int)Math.Round(Y) + 1, Width, Height));
            }
            else
            {
                int step = Math.Sign(Vy);
                int testY = (int)Math.Round(Y);
                while (step != 0 && !stage.CheckCollision(finalX, testY + step, Width, Height))
                {
                    testY += step;
                }
                Y = testY;

                if (Vy > 0)
                    IsGrounded = true;

                Vy = 0;
            }
        }

        public void Render(ScreenBuffer buffer)
        {
            ActiveSprite.Render(buffer, (int)Math.Round(X), (int)Math.Round(Y));
        }
    }
}
