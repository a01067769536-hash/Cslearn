using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace ShapeShiftConsoleGame
{
    public enum GameState
    {
        Title,
        Playing,
        Result,
        AllClear
    }

    public class Particle
    {
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public double Life;
        public double MaxLife;
        public string Symbol;
        public ConsoleColor Color;
        public bool HasGravity;

        public Particle(double x, double y, double vx, double vy, double life, string symbol, ConsoleColor color, bool hasGravity = true)
        {
            X = x;
            Y = y;
            Vx = vx;
            Vy = vy;
            Life = life;
            MaxLife = life;
            Symbol = symbol;
            Color = color;
            HasGravity = hasGravity;
        }
    }

    public class GameManager
    {
        private const int LogicalWidth = 50;
        private const int LogicalHeight = 25;

        private readonly ScreenBuffer _buffer;
        private readonly Stage[] _stages;
        private readonly Player _player;
        private readonly Random _rng = new();

        private GameState _state = GameState.Title;
        private int _currentStageIndex = 0;
        private double _stageElapsedTime = 0;
        private double _totalClearTime = 0;
        private int _deathCount = 0;

        // 최고 기록 저장 (세션 유지)
        private readonly double[] _bestStageTimes;
        private double _bestTotalTime = double.MaxValue;
        private bool _isNewRecord = false;

        // 게임 주스 상태 변수
        private readonly List<Particle> _particles = new();
        private double _shakeTimer = 0;
        private int _shakeIntensity = 0;
        private double _hitstopTimer = 0;
        private bool _pendingDeath = false;

        private readonly Sprite _titleBannerSprite;

        public GameManager()
        {
            _buffer = new ScreenBuffer(LogicalWidth, LogicalHeight);
            _stages = Stage.CreateStages();
            _bestStageTimes = new double[_stages.Length];
            for (int i = 0; i < _bestStageTimes.Length; i++)
                _bestStageTimes[i] = double.MaxValue;

            _player = new Player(_stages[0].SpawnX, _stages[0].SpawnY);

            // 플레이어 액션 이벤트 연결 (게임 주스)
            _player.OnShapeChanged += (x, y, color) =>
            {
                SpawnBurstParticles(x, y, 8, 12.0, 0.25, "++", color, hasGravity: false);
            };

            _player.OnJumped += (x, y) =>
            {
                SpawnBurstParticles(x, y, 5, 8.0, 0.22, "..", ConsoleColor.Gray, hasGravity: false);
            };

            _player.OnLanded += (x, y, impactVy) =>
            {
                SpawnBurstParticles(x, y, 6, 10.0, 0.25, "--", ConsoleColor.White, hasGravity: false);
                if (impactVy > 26.0)
                {
                    TriggerShake(0.12, 1);
                }
            };

            _player.OnSpeedTrail += (x, y, color) =>
            {
                _particles.Add(new Particle(x, y, 0, 0, 0.14, "::", color, hasGravity: false));
            };

            // 이스케이프 문자(\\)를 사용한 타이틀 배너 스프라이트
            _titleBannerSprite = new Sprite(new List<string[]>
            {
                new[]
                {
                    "  +--+    /\\    /\\  ",
                    "  |[]|   /__\\   \\/  "
                },
                new[]
                {
                    "  +==+    /\\   (|)  ",
                    "  |{}|   /==\\  (|)  "
                }
            }, 0.35, ConsoleColor.Cyan);
        }

        private void TriggerShake(double duration, int intensity)
        {
            _shakeTimer = Math.Max(_shakeTimer, duration);
            _shakeIntensity = Math.Max(_shakeIntensity, intensity);
        }

        private void SpawnBurstParticles(double x, double y, int count, double maxSpeed, double life, string symbol, ConsoleColor color, bool hasGravity = true)
        {
            for (int i = 0; i < count; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2;
                double speed = (0.3 + _rng.NextDouble() * 0.7) * maxSpeed;
                double vx = Math.Cos(angle) * speed;
                double vy = Math.Sin(angle) * speed - (hasGravity ? 6.0 : 0);
                _particles.Add(new Particle(x, y, vx, vy, life * (0.7 + _rng.NextDouble() * 0.5), symbol, color, hasGravity));
            }
        }

        public void Run()
        {
            var stopwatch = Stopwatch.StartNew();
            double lastTime = stopwatch.Elapsed.TotalSeconds;

            while (true)
            {
                double now = stopwatch.Elapsed.TotalSeconds;
                double dt = Math.Min(now - lastTime, 0.05);
                lastTime = now;

                Input.Update();

                if (Input.IsKeyDown(ConsoleKey.Escape))
                    break;

                Update(dt);
                Render();

                Thread.Sleep(16);
            }

            Console.ResetColor();
            Console.Clear();
        }

        private void Update(double dt)
        {
            if (_shakeTimer > 0)
            {
                _shakeTimer -= dt;
                _buffer.OffsetX = _rng.Next(-_shakeIntensity, _shakeIntensity + 1);
                _buffer.OffsetY = _rng.Next(-_shakeIntensity, _shakeIntensity + 1);
            }
            else
            {
                _shakeIntensity = 0;
                _buffer.OffsetX = 0;
                _buffer.OffsetY = 0;
            }

            UpdateParticles(dt);

            if (_hitstopTimer > 0)
            {
                _hitstopTimer -= dt;
                if (_hitstopTimer <= 0 && _pendingDeath)
                {
                    _pendingDeath = false;
                    Stage currentStage = _stages[_currentStageIndex];
                    _player.Reset(currentStage.SpawnX, currentStage.SpawnY);
                }
                return;
            }

            switch (_state)
            {
                case GameState.Title:
                    _titleBannerSprite.Update(dt);
                    if (Input.IsKeyUp(ConsoleKey.Enter) || Input.IsKeyUp(ConsoleKey.Spacebar))
                    {
                        _currentStageIndex = 0;
                        _totalClearTime = 0;
                        _deathCount = 0;
                        StartStage(_currentStageIndex);
                    }
                    break;

                case GameState.Playing:
                    _stageElapsedTime += dt;
                    Stage currentStage = _stages[_currentStageIndex];

                    // R키로 현재 스테이지 즉시 재시작
                    if (Input.IsKeyDown(ConsoleKey.R))
                    {
                        _deathCount++;
                        StartStage(_currentStageIndex);
                        return;
                    }

                    _player.Update(dt, currentStage);

                    int px = (int)Math.Round(_player.X);
                    int py = (int)Math.Round(_player.Y);

                    if (currentStage.CheckHazard(px, py, _player.Width, _player.Height))
                    {
                        _deathCount++;
                        TriggerShake(0.25, 2);
                        SpawnBurstParticles(_player.X + 1, _player.Y + 1, 18, 22.0, 0.45, "**", ConsoleColor.Red, hasGravity: true);
                        _hitstopTimer = 0.14;
                        _pendingDeath = true;
                    }
                    else if (currentStage.CheckGoal(px, py, _player.Width, _player.Height))
                    {
                        _totalClearTime += _stageElapsedTime;
                        _isNewRecord = _stageElapsedTime < _bestStageTimes[_currentStageIndex];
                        if (_isNewRecord)
                            _bestStageTimes[_currentStageIndex] = _stageElapsedTime;

                        SpawnBurstParticles(_player.X + 1, _player.Y + 1, 24, 20.0, 0.6, "<>", ConsoleColor.Cyan, hasGravity: true);
                        TriggerShake(0.15, 1);
                        _state = GameState.Result;
                    }
                    break;

                case GameState.Result:
                    if (Input.IsKeyUp(ConsoleKey.Enter) || Input.IsKeyUp(ConsoleKey.Spacebar))
                    {
                        if (_currentStageIndex + 1 < _stages.Length)
                        {
                            _currentStageIndex++;
                            StartStage(_currentStageIndex);
                        }
                        else
                        {
                            _isNewRecord = _totalClearTime < _bestTotalTime;
                            if (_isNewRecord)
                                _bestTotalTime = _totalClearTime;
                            _state = GameState.AllClear;
                        }
                    }
                    break;

                case GameState.AllClear:
                    if (Input.IsKeyUp(ConsoleKey.Enter) || Input.IsKeyUp(ConsoleKey.Spacebar))
                    {
                        _state = GameState.Title;
                    }
                    break;
            }
        }

        private void UpdateParticles(double dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                if (p.HasGravity)
                    p.Vy += 32.0 * dt;

                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
            }
        }

        private void StartStage(int index)
        {
            Stage stage = _stages[index];
            _player.Reset(stage.SpawnX, stage.SpawnY);
            _stageElapsedTime = 0;
            _particles.Clear();
            _state = GameState.Playing;
        }

        private void Render()
        {
            _buffer.Clear();

            switch (_state)
            {
                case GameState.Title:
                    RenderTitle();
                    break;
                case GameState.Playing:
                    RenderPlaying();
                    break;
                case GameState.Result:
                    RenderResult();
                    break;
                case GameState.AllClear:
                    RenderAllClear();
                    break;
            }

            foreach (var p in _particles)
            {
                _buffer.DrawCell((int)Math.Round(p.X), (int)Math.Round(p.Y), p.Symbol, p.Color);
            }

            _buffer.Present();
        }

        private void RenderTitle()
        {
            _buffer.DrawText(15, 2, "======================================", ConsoleColor.DarkCyan);
            _buffer.DrawText(15, 3, "   SHAPE SHIFT STAGE (10 STAGES)      ", ConsoleColor.White);
            _buffer.DrawText(15, 4, "======================================", ConsoleColor.DarkCyan);

            _titleBannerSprite.Render(_buffer, 20, 6);

            _buffer.DrawText(10, 10, "[1] SQUARE   : SLOW ON SLOPES / HIGH STOP", ConsoleColor.Cyan);
            _buffer.DrawText(10, 11, "[2] TRIANGLE : ROLL UP UPHILL (//) / HIGH JUMP", ConsoleColor.Yellow);
            _buffer.DrawText(10, 12, "[3] CIRCLE   : FAST DOWNHILL (\\\\) / NO UPHILL", ConsoleColor.Green);

            _buffer.DrawText(11, 15, "MOVE: A/D | JUMP: SPACE | RETRY: R", ConsoleColor.Gray);

            if (_bestTotalTime < double.MaxValue)
            {
                _buffer.DrawText(15, 17, $"SESSION BEST ALL-CLEAR: {_bestTotalTime:F2}s", ConsoleColor.Magenta);
            }

            _buffer.DrawText(14, 20, "PRESS & RELEASE [ENTER] TO START", ConsoleColor.White);
        }

        private void RenderPlaying()
        {
            Stage stage = _stages[_currentStageIndex];
            stage.Render(_buffer);

            if (!_pendingDeath)
            {
                _player.Render(_buffer);
            }

            string topHud = $"{stage.Title} - {stage.Hint}";
            _buffer.DrawText(1, 0, topHud, ConsoleColor.Yellow, applyShake: false);

            string shapeName = _player.CurrentShape switch
            {
                PlayerShape.Square => "[1]네모",
                PlayerShape.Triangle => "[2]세모",
                PlayerShape.Circle => "[3]동그라미",
                _ => ""
            };

            string hud = $"STG {_currentStageIndex + 1}/{_stages.Length} | {shapeName} | TIME:{_stageElapsedTime:F1}s | DEATH:{_deathCount} | [R]재시작";
            _buffer.DrawText(1, LogicalHeight - 1, hud, ConsoleColor.White, applyShake: false);
        }

        private void RenderResult()
        {
            _buffer.DrawText(15, 5, "************************************", ConsoleColor.Yellow);
            _buffer.DrawText(15, 6, $"     STAGE {_currentStageIndex + 1} CLEAR RESULT!       ", ConsoleColor.Green);
            _buffer.DrawText(15, 7, "************************************", ConsoleColor.Yellow);

            _buffer.DrawText(16, 10, $"STAGE TIME  : {_stageElapsedTime:F2} sec", ConsoleColor.White);
            _buffer.DrawText(16, 11, $"BEST TIME   : {_bestStageTimes[_currentStageIndex]:F2} sec", ConsoleColor.Magenta);
            _buffer.DrawText(16, 12, $"TOTAL TIME  : {_totalClearTime:F2} sec", ConsoleColor.Cyan);
            _buffer.DrawText(16, 13, $"DEATH COUNT : {_deathCount}", ConsoleColor.Red);

            if (_isNewRecord)
            {
                _buffer.DrawText(19, 15, "★ NEW STAGE RECORD! ★", ConsoleColor.Yellow);
            }

            string nextMsg = (_currentStageIndex + 1 < _stages.Length)
                ? "RELEASE [ENTER] FOR NEXT STAGE ->"
                : "RELEASE [ENTER] FOR FINAL SUMMARY ->";

            _buffer.DrawText(14, 18, nextMsg, ConsoleColor.Yellow);
        }

        private void RenderAllClear()
        {
            _buffer.DrawText(14, 5, "========================================", ConsoleColor.Green);
            _buffer.DrawText(14, 6, "   CONGRATULATIONS! ALL 10 STAGES!      ", ConsoleColor.White);
            _buffer.DrawText(14, 7, "========================================", ConsoleColor.Green);

            _buffer.DrawText(16, 10, $"FINAL TOTAL TIME : {_totalClearTime:F2} sec", ConsoleColor.Cyan);
            _buffer.DrawText(16, 11, $"BEST TOTAL TIME  : {_bestTotalTime:F2} sec", ConsoleColor.Magenta);
            _buffer.DrawText(16, 12, $"TOTAL DEATHS     : {_deathCount}", ConsoleColor.Yellow);

            if (_isNewRecord)
            {
                _buffer.DrawText(18, 14, "★ NEW ALL-CLEAR RECORD! ★", ConsoleColor.Green);
            }

            _buffer.DrawText(13, 18, "RELEASE [ENTER] TO RETURN TO TITLE", ConsoleColor.White);
        }
    }
}
