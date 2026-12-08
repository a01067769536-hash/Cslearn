using System;

namespace ShapeShiftConsoleGame
{
    public class Stage
    {
        public int StageNumber { get; }
        public string Title { get; }
        public string Hint { get; }
        public char[,] Map { get; }
        public int Width => Map.GetLength(1);
        public int Height => Map.GetLength(0);

        public double SpawnX { get; private set; }
        public double SpawnY { get; private set; }

        public Stage(int stageNumber, string title, string hint, string[] layout)
        {
            StageNumber = stageNumber;
            Title = title;
            Hint = hint;

            int h = layout.Length;
            int w = layout[0].Length;
            Map = new char[h, w];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char c = x < layout[y].Length ? layout[y][x] : ' ';
                    if (c == 'P')
                    {
                        SpawnX = x;
                        SpawnY = y;
                        Map[y, x] = ' ';
                    }
                    else
                    {
                        Map[y, x] = c;
                    }
                }
            }
        }

        public bool CheckCollision(int logicalX, int logicalY, int width, int height)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int checkX = logicalX + dx;
                    int checkY = logicalY + dy;

                    if (checkX < 0 || checkX >= Width || checkY < 0 || checkY >= Height)
                        return true;

                    char tile = Map[checkY, checkX];
                    // 이스케이프 문자(\\)로 역슬래시 타일 판정
                    if (tile == '#' || tile == '/' || tile == '\\')
                        return true;
                }
            }
            return false;
        }

        public char GetSlopeType(int logicalX, int logicalY, int width, int height)
        {
            int footY = logicalY + height;
            if (footY < 0 || footY >= Height) return ' ';

            for (int dx = 0; dx < width; dx++)
            {
                int checkX = logicalX + dx;
                if (checkX >= 0 && checkX < Width)
                {
                    char tile = Map[footY, checkX];
                    if (tile == '/' || tile == '\\')
                        return tile;
                }
            }
            return ' ';
        }

        public bool IsUphillAhead(int targetX, int currY, int width, int height)
        {
            for (int dy = 0; dy <= height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int checkX = targetX + dx;
                    int checkY = currY + dy;
                    if (checkX >= 0 && checkX < Width && checkY >= 0 && checkY < Height)
                    {
                        if (Map[checkY, checkX] == '/')
                            return true;
                    }
                }
            }
            return false;
        }

        public bool CheckHazard(int logicalX, int logicalY, int width, int height)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int checkX = logicalX + dx;
                    int checkY = logicalY + dy;
                    if (checkX >= 0 && checkX < Width && checkY >= 0 && checkY < Height)
                    {
                        if (Map[checkY, checkX] == '^')
                            return true;
                    }
                }
            }
            return false;
        }

        public bool CheckGoal(int logicalX, int logicalY, int width, int height)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int checkX = logicalX + dx;
                    int checkY = logicalY + dy;
                    if (checkX >= 0 && checkX < Width && checkY >= 0 && checkY < Height)
                    {
                        if (Map[checkY, checkX] == 'G')
                            return true;
                    }
                }
            }
            return false;
        }

        public void Render(ScreenBuffer buffer)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    char tile = Map[y, x];
                    switch (tile)
                    {
                        case '#':
                            buffer.DrawCell(x, y, "[]", ConsoleColor.DarkGray);
                            break;
                        case '/':
                            buffer.DrawCell(x, y, "//", ConsoleColor.Yellow);
                            break;
                        case '\\':
                            buffer.DrawCell(x, y, "\\\\", ConsoleColor.Green);
                            break;
                        case '^':
                            buffer.DrawCell(x, y, "/\\", ConsoleColor.Red);
                            break;
                        case 'G':
                            buffer.DrawCell(x, y, "<>", ConsoleColor.Cyan);
                            break;
                    }
                }
            }
        }

        public static Stage[] CreateStages()
        {
            return new[]
            {
                // STAGE 1: 기본 점프와 가시 피하기
                new Stage(1, "STG 1: FIRST STEPS", "[1]네모의 안정적인 점프로 가시를 건너세요!", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#                                                #",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                  ^^^^          #",
                    "#                                 ######         #",
                    "#                                                #",
                    "#                         ######                 #",
                    "#                                                #",
                    "#                  ^^^^                          #",
                    "#                 ######                         #",
                    "#                                                #",
                    "#  P       ^^^^                                  #",
                    "##################                               #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 2: 오르막길과 세모 변신
                new Stage(2, "STG 2: UPHILL ROLL", "오르막(//)은 [2]세모로 변신해 빠르게 굴러 올라가세요!", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                       ///      #",
                    "#                                    ///         #",
                    "#                                 ///            #",
                    "#                         ########               #",
                    "#                     ^                          #",
                    "#                 ######                         #",
                    "#            ^                                   #",
                    "#        ######                                  #",
                    "#                                                #",
                    "#  P                                             #",
                    "######                                           #",
                    "#     ^^                                         #",
                    "#     ####                                       #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 3: 내리막 가속과 동그라미 도약
                new Stage(3, "STG 3: DOWNHILL LEAP", "내리막(\\\\)에서 [3]동그라미로 가속해 가시 너머로 도약!", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#  P                                             #",
                    "#####                                            #",
                    "#    \\\\\\                                         #",
                    "#       \\\\\\                                      #",
                    "#          \\\\\\                                   #",
                    "#             \\\\\\                                #",
                    "#                \\\\\\                             #",
                    "#                   \\\\\\\\                         #",
                    "#                                     ^^^        #",
                    "#                                    #####       #",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                                #",
                    "#                                 #######        #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 4: 높은 벽과 세모 하이점프
                new Stage(4, "STG 4: HIGH JUMP", "[2]세모는 점프력이 가장 높습니다! 높은 발판을 넘으세요.", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                    ####        #",
                    "#                                                #",
                    "#                              ####              #",
                    "#                                                #",
                    "#                        ####                    #",
                    "#                                                #",
                    "#                  ####                          #",
                    "#                                                #",
                    "#            ####                                #",
                    "#                                                #",
                    "#  P   ####                                      #",
                    "######                                           #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 5: 급정거와 정밀 착지
                new Stage(5, "STG 5: PRECISION STOP", "착지 직전 [1]네모로 변신해 미끄러짐을 막으세요!", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#  P                                             #",
                    "#####                                            #",
                    "#    \\\\\\                                         #",
                    "#       \\\\\\                                      #",
                    "#          \\\\\\                                   #",
                    "#             \\\\\\                                #",
                    "#                \\\\\\                             #",
                    "#                                                #",
                    "#                        ^^    ^^                #",
                    "#                       ####  ####               #",
                    "#                                                #",
                    "#                                      ^^    GG  #",
                    "#                                     #### ######",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 6: V자 계곡 돌파
                new Stage(6, "STG 6: THE VALLEY", "[3]내리막 가속 -> 공중에서 [2]세모 전환 -> 오르막 등반!", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#  P                                         GG  #",
                    "####                                         GG  #",
                    "#   \\\\\\                                    ######",
                    "#      \\\\\\                              ///      #",
                    "#         \\\\\\                        ///         #",
                    "#            \\\\\\                  ///            #",
                    "#               \\\\\\            ///               #",
                    "#                  \\\\\\      ///                  #",
                    "#                     ######                     #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 7: 가시 천장 아래 질주
                                // STAGE 7: 가시 천장 아래 질주 (점프 높이 제어)
                new Stage(7, "STG 7: LOW CEILING", "천장 가시(^)를 피해 점프 높이를 짧게 조절하세요!", new[]
                {
                    "##################################################",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#        ################################        #",
                    "#          ^^^^        ^^^^        ^^^^          #",
                    "#                                                #",
                    "#                                                #",
                    "#  P                                         GG  #",
                    "######     ^^^^        ^^^^        ^^^^    ######",
                    "#         ######      ######      ######         #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),


                // STAGE 8: 계단식 오르막과 가시 함정
                new Stage(8, "STG 8: STAIRWAY TO HELL", "오르막 끝마다 가시가 있습니다. 점프 타이밍 주의!", new[]
                {
                    "##################################################",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                     ^ ///      #",
                    "#                                  #####         #",
                    "#                             ^ ///              #",
                    "#                          #####                 #",
                    "#                     ^ ///                      #",
                    "#                  #####                         #",
                    "#             ^ ///                              #",
                    "#          #####                                 #",
                    "#     ^ ///                                      #",
                    "#  P ###                                         #",
                    "#####                                            #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 9: 초고속 롱점프
                new Stage(9, "STG 9: LEAP OF FAITH", "긴 내리막에서 [3]동그라미 최고 속도로 끝까지 날아가세요!", new[]
                {
                    "##################################################",
                    "#  P                                             #",
                    "####                                             #",
                    "#   \\\\\\                                          #",
                    "#      \\\\\\                                       #",
                    "#         \\\\\\                                    #",
                    "#            \\\\\\                                 #",
                    "#               \\\\\\                              #",
                    "#                  \\\\\\                           #",
                    "#                     \\\\\\                        #",
                    "#                        \\\\\\\\                    #",
                    "#                                                #",
                    "#                                                #",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                }),

                // STAGE 10: 최종 시련 (IWBTG TRIAL)
                new Stage(10, "STG 10: FINAL TRIAL", "모든 도형의 특성을 총동원해 마지막 관문을 돌파하세요!", new[]
                {
                    "##################################################",
                    "#                                            GG  #",
                    "#                                            GG  #",
                    "#                                          ######",
                    "#                                       ///      #",
                    "#                                    ///         #",
                    "#                                 ///            #",
                    "#                           ######               #",
                    "#                        ^^^                     #",
                    "#                       #####                    #",
                    "#  P                                             #",
                    "####                 ######                      #",
                    "#   \\\\\\                                          #",
                    "#      \\\\\\                                       #",
                    "#         \\\\\\                                    #",
                    "#            \\\\\\\\                                #",
                    "#                                                #",
                    "#                     ####                       #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#                                                #",
                    "#^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^#",
                    "##################################################"
                })
            };
        }
    }
}
