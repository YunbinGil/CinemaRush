using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 아이콘 전용 low poly 모델. 게임 속 물건의 색과 형태를 따르되, 아이콘 팩처럼 각진 면과 단색으로 만든다.
    /// 카메라는 +Z를 본다(X 오른쪽, Y 위, -Z가 보는 사람 쪽).
    /// </summary>
    internal static class LowPolyIconModels
    {
        private static readonly Color Red = Hex("B02A32");
        private static readonly Color RedDark = Hex("7E2028");
        private static readonly Color White = Hex("EDE6DA");
        private static readonly Color LidGray = Hex("C9C8CE");
        private static readonly Color LidLight = Hex("DEDDE2");
        private static readonly Color Slate = Hex("55515C");

        /// <summary>품목에 맞는 모델. 만들 줄 모르는 품목이면 null.</summary>
        public static LowPolyModel Create(string itemName)
        {
            var m = new LowPolyModel();
            switch (itemName)
            {
                case "Item_bun_raw": Bun(m, RawBun); break;
                case "Item_bun_warm": Bun(m, WarmBun); break;
                case "Item_bun_packed": PackedBun(m); break;
                case "Item_bun_wrapper": Wrapper(m); break;
                case "Menu_hotdog": Hotdog(m); break;
                case "Item_sausage_raw": Sausage(m, Hex("D9665C"), Hex("D9665C")); break;
                case "Item_sausage_cooked": Sausage(m, Hex("A8502C"), Hex("5E2A1B")); break;
                case "Item_sausage_burnt": Sausage(m, Hex("46302C"), Hex("1F1718")); break;
                case "Item_sauce_ketchup": Packet(m, Hex("B8262C"), Tomato); break;
                case "Item_sauce_mustard": Packet(m, Hex("E0A019"), Mustard); break;
                case "Item_sauce_pickle": Packet(m, Hex("3F8C3A"), Pickle); break;
                case "Item_sauce_cheese": Packet(m, Hex("EE7F16"), Cheese); break;
                case "Item_sauce_chili": Packet(m, Hex("7A1824"), Chili); break;
                case "Item_popcorn_bucket_regular": Bucket(m, 0.62f, 0.45f, 1.45f, 12, false); break;
                case "Item_popcorn_bucket_large": Bucket(m, 0.82f, 0.58f, 1.55f, 16, false); break;
                case "Menu_popcorn_regular": Bucket(m, 0.62f, 0.45f, 1.45f, 12, true); break;
                case "Menu_popcorn_large": Bucket(m, 0.82f, 0.58f, 1.55f, 16, true); break;
                case "popcorn_burnt": Bucket(m, 0.62f, 0.45f, 1.45f, 12, true, BurntCorn); break;
                case "Item_corn_cup": CornCup(m); break;
                case "corn_cup_empty": CornCup(m, filled: false); break;
                case "Item_soda_cup": SodaCup(m); break;
                case "Item_soda_lid": Lid(m); break;
                case "Item_receipt": Receipt(m); break;
                case "Item_radio": m = ScreeningToolBuilder.RadioIcon(); break;
                case "Item_thermometer": m = ScreeningToolBuilder.ThermometerIcon(); break;
                default: return null;
            }
            return m;
        }

        // ─── 음식 ────────────────────────────────────────────────────────────

        // 빵 색: 잘린 윗면, 속, 옆 껍질, 바닥, 양 끝
        private static readonly Color[] RawBun = { Hex("E6D2A4"), Hex("D9BD84"), Hex("E3BC7A"), Hex("B9864A"), Hex("C99A58") };
        private static readonly Color[] WarmBun = { Hex("DDBE84"), Hex("C99A55"), Hex("D18F3C"), Hex("8A4E1E"), Hex("9C5C22") };

        // 팩의 핫도그처럼 윗면이 평평하게 잘린 U자 단면을 길이(Z) 방향으로 뽑고 양 끝을 오므린다.
        private static void BunShell(LowPolyModel m, Color[] colors)
        {
            Vector2[] section =
            {
                new(-0.38f, -0.45f), new(0.38f, -0.45f), new(0.74f, -0.2f), new(0.76f, 0.14f), new(0.62f, 0.36f),
                new(0.3f, 0.36f), new(0.2f, -0.06f), new(-0.2f, -0.06f), new(-0.3f, 0.36f), new(-0.62f, 0.36f),
                new(-0.76f, 0.14f), new(-0.74f, -0.2f),
            };
            // 변마다 쓰는 색 번호 (section[i] → section[i + 1])
            int[] edge = { 3, 3, 2, 2, 0, 1, 1, 1, 0, 2, 2, 3 };
            int[] cap = { 0, 1, 6, 0, 6, 7, 1, 2, 6, 2, 3, 6, 3, 5, 6, 3, 4, 5, 0, 7, 11, 11, 7, 10, 10, 7, 8, 10, 8, 9 };
            float[] zs = { -1.25f, -1.02f, -0.38f, 0.38f, 1.02f, 1.25f };
            float[] widths = { 0.7f, 0.93f, 1f, 1.03f, 0.95f, 0.72f };

            Vector3 Point(int station, int i) =>
                new(section[i].x * widths[station] * 1.22f, section[i].y * Mathf.Lerp(1f, widths[station], 0.6f) * 1.3f, zs[station]);

            for (int station = 0; station < zs.Length - 1; station++)
                for (int i = 0; i < section.Length; i++)
                {
                    int next = (i + 1) % section.Length;
                    Vector2 step = section[next] - section[i];
                    m.Quad(Point(station, i), Point(station, next), Point(station + 1, next), Point(station + 1, i),
                        colors[edge[i]], new Vector3(step.y * 1.3f, -step.x * 1.22f, 0f));
                }

            foreach (int station in new[] { 0, zs.Length - 1 })
                for (int i = 0; i < cap.Length; i += 3)
                    m.Triangle(Point(station, cap[i]), Point(station, cap[i + 1]), Point(station, cap[i + 2]),
                        colors[4], station == 0 ? Vector3.back : Vector3.forward);
        }

        // 길이 방향이 왼쪽 아래 → 오른쪽 위로 가고, 왼쪽 끝이 앞으로 나오게 돌린다.
        private static void TiltBun(LowPolyModel m) => m.Rotate(
            Quaternion.Euler(0f, 0f, 22f) * Quaternion.Euler(-36f, 0f, 0f) * Quaternion.Euler(0f, 50f, 0f));

        private static void Bun(LowPolyModel m, Color[] colors)
        {
            BunShell(m, colors);
            TiltBun(m);
        }

        // 비닐 봉지 안의 빵: 빵 전체를 반투명 비닐이 덮고, 양 끝은 톱니 모양으로 눌러 붙였다. 상표 띠는 비닐 겉면에 붙는다.
        private static void PackedBun(LowPolyModel m)
        {
            Color film = new(0.8f, 0.92f, 1f, 0.16f), gloss = new(1f, 1f, 1f, 0.5f), seal = new(0.62f, 0.78f, 0.9f, 0.8f);
            const float centerY = -0.04f;
            const int sides = 16;
            // (z, 반폭, 반높이)
            Vector3[] rings =
            {
                new(-1.85f, 1.08f, 0.02f), new(-1.55f, 1.0f, 0.3f), new(-1.25f, 1.08f, 0.66f), new(-0.5f, 1.18f, 0.72f),
                new(0.5f, 1.18f, 0.72f), new(1.25f, 1.08f, 0.66f), new(1.55f, 1.0f, 0.3f), new(1.85f, 1.08f, 0.02f),
            };

            // 모서리가 둥근 납작한 단면 위의 점. grow 는 겉에 덧붙일 때 살짝 띄우는 배율.
            Vector3 Surface(Vector3 ring, float angle, float grow = 1f)
            {
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                return new Vector3(Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.6f) * ring.y * grow,
                    centerY + Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.7f) * ring.z * grow, ring.x);
            }
            void Skin(Vector3 from, Vector3 to, int first, int last, Color color, float grow)
            {
                for (int i = first; i < last; i++)
                {
                    float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides, mid = (a + b) * 0.5f;
                    m.Quad(Surface(from, a, grow), Surface(from, b, grow), Surface(to, b, grow), Surface(to, a, grow),
                        color, new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f));
                }
            }

            BunShell(m, RawBun);
            for (int i = 0; i < rings.Length - 1; i++) Skin(rings[i], rings[i + 1], 0, sides, film, 1f);

            // 비닐의 반사광 두 줄
            for (int i = 2; i < 5; i++)
            {
                Skin(rings[i], rings[i + 1], 5, 6, gloss, 1.01f);
                Skin(rings[i], rings[i + 1], 1, 2, gloss, 1.01f);
            }

            // 양 끝 접합부
            const int teeth = 5;
            foreach (float z in new[] { -1f, 1f })
            {
                float inner = z * 1.85f, outer = z * 2.05f, half = 1.08f;
                m.Quad(new Vector3(-half, centerY, inner), new Vector3(half, centerY, inner),
                    new Vector3(half, centerY, outer), new Vector3(-half, centerY, outer), seal, Vector3.up);
                for (int i = 0; i < teeth; i++)
                {
                    float width = half * 2f / teeth, x = -half + i * width;
                    m.Triangle(new Vector3(x, centerY, outer), new Vector3(x + width, centerY, outer),
                        new Vector3(x + width * 0.5f, centerY, z * 2.22f), seal, Vector3.up);
                }
            }

            // 비닐 윗면의 상표 띠와 글자 네 칸
            Vector3 back = new(-0.42f, 1.18f, 0.72f), front = new(0.42f, 1.18f, 0.72f);
            Skin(back, front, 2, 6, Hex("A8372B"), 1.03f);
            float top = centerY + 0.72f * 1.03f + 0.02f;
            for (int i = 0; i < 4; i++)
            {
                float x = -0.62f + i * 0.33f;
                m.Quad(new Vector3(x, top, -0.17f), new Vector3(x + 0.24f, top, -0.17f),
                    new Vector3(x + 0.24f, top, 0.17f), new Vector3(x, top, 0.17f), White, Vector3.up);
            }
            TiltBun(m);
        }

        // 구겨진 비닐
        private static void Wrapper(LowPolyModel m)
        {
            var random = new System.Random(72);
            m.Rock(Vector3.zero, new Vector3(1.1f, 0.45f, 0.8f), Hex("DCE8EE"), random, 0.35f);
            m.Rock(new Vector3(0.7f, 0.1f, 0.35f), new Vector3(0.6f, 0.3f, 0.5f), Hex("C4D6E0"), random, 0.4f);
        }

        // 우리 핫도그에는 채소가 없다: 빵, 소시지, 머스타드.
        private static void Hotdog(LowPolyModel m)
        {
            BunShell(m, WarmBun);

            var sausage = Capsule(3.15f, 0.37f, 4);
            int last = sausage.Length - 2;
            m.Lathe(sausage, 7, (ring, _) => ring == 0 || ring == last ? Hex("5E2A1B") : Hex("A8552C"),
                At(0f, 0.3f, 0f, 90f, 0f, 0f), Vector3.one, 0.008f);

            var tube = Capsule(1f, 0.075f);
            Vector3 previous = new(-0.14f, 0.67f, -1.05f);
            for (int i = 1; i <= 7; i++)
            {
                var point = new Vector3(i % 2 == 0 ? -0.14f : 0.14f, 0.67f, -1.05f + i * 0.3f);
                Vector3 delta = point - previous;
                var matrix = Matrix4x4.TRS((point + previous) * 0.5f, Quaternion.FromToRotation(Vector3.up, delta),
                    new Vector3(1f, delta.magnitude + 0.08f, 1f));
                m.Lathe(tube, 5, (_, _) => Hex("F0CC3C"), matrix, Vector3.one, 0f);
                previous = point;
            }
            TiltBun(m);
        }

        private static void Sausage(LowPolyModel m, Color skin, Color mark)
        {
            var profile = Capsule(2.7f, 0.34f, 9);
            // 몇 개의 띠를 어둡게 칠해 구운 자국을 낸다.
            m.Lathe(profile, 7, (ring, side) => (ring == 3 || ring == 5 || ring == 7) && side is >= 2 and <= 5 ? mark : skin,
                At(0f, 0f, 0f, 0f, 0f, -90f), Vector3.one, 0.015f);
            m.Rotate(Quaternion.Euler(0f, 0f, 38f) * Quaternion.Euler(-30f, 0f, 0f));
        }

        private static readonly Color[] PoppedCorn = { Hex("F6E7B4"), Hex("FBF0CC"), Hex("EBC866") };
        private static readonly Color[] BurntCorn = { Hex("46302C"), Hex("2A1D1C"), Hex("6B4A32") };

        private static void Bucket(LowPolyModel m, float top, float bottom, float height, int sides, bool filled, Color[] corn = null)
        {
            float inner = 0.06f;
            m.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(bottom, 0f), new Vector2(top, height),
                new Vector2(top + 0.05f, height), new Vector2(top + 0.05f, height + 0.1f),
                new Vector2(top - inner, height + 0.1f), new Vector2(bottom - inner, 0.1f), new Vector2(0f, 0.1f),
            }, sides, (ring, side) => ring == 1 ? (side % 2 == 0 ? Red : White) : ring >= 5 ? LidGray : White,
                Matrix4x4.identity, Vector3.one, 0f);

            if (filled)
            {
                var random = new Random(7);
                corn ??= PoppedCorn;
                for (int layer = 0; layer < 3; layer++)
                {
                    float radius = (top - 0.14f) * (1f - layer * 0.3f);
                    int count = 15 - layer * 5;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = i * 2.4f + layer;
                        float r = radius * Mathf.Sqrt((i + 0.5f) / count);
                        var center = new Vector3(Mathf.Cos(angle) * r, height + 0.04f + layer * 0.17f, Mathf.Sin(angle) * r);
                        m.Rock(center, Vector3.one * 0.19f, corn[random.Next(corn.Length)], random, 0.45f);
                    }
                }
            }
            m.Rotate(Quaternion.Euler(-24f, 0f, 0f) * Quaternion.Euler(0f, 9f, 0f));
        }

        private static void CornCup(LowPolyModel m, bool filled = true)
        {
            m.Lathe(Cup(0.55f, 0.42f, 1.3f), 8, (ring, _) => ring >= 3 ? Hex("D8A066") : Hex("AD7138"),
                Matrix4x4.identity, Vector3.one, 0f);
            var random = new Random(3);
            Color[] corn = { Hex("F4C21F"), Hex("FFD640"), Hex("E2A414") };
            for (int i = 0; filled && i < 26; i++)
            {
                float angle = i * 2.4f;
                float r = 0.4f * Mathf.Sqrt((i + 0.5f) / 26f);
                var center = new Vector3(Mathf.Cos(angle) * r, 1.36f - r * 0.3f, Mathf.Sin(angle) * r);
                m.Rock(center, new Vector3(0.13f, 0.15f, 0.13f), corn[random.Next(corn.Length)], random, 0.25f);
            }
            m.Rotate(Quaternion.Euler(-27f, 0f, 0f));
        }

        // 가져온 탄산 그림(Icon_Cup_Drink_LP)과 같은 색을 쓴다.
        private static void SodaCup(LowPolyModel m)
        {
            m.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.4f, 0f), new Vector2(0.43f, 0.16f), new Vector2(0.6f, 1.45f),
                new Vector2(0.66f, 1.45f), new Vector2(0.66f, 1.56f), new Vector2(0.54f, 1.56f),
                new Vector2(0.38f, 0.2f), new Vector2(0f, 0.2f),
            }, 8, (ring, _) => ring <= 1 ? Slate : ring == 2 ? Red : ring <= 5 ? LidGray : RedDark,
                Matrix4x4.identity, Vector3.one, 0f);
            m.Rotate(Quaternion.Euler(-24f, 0f, 0f) * Quaternion.Euler(0f, 12f, 0f));
        }

        private static void Lid(LowPolyModel m)
        {
            m.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.16f), new Vector2(0.86f, 0.2f),
                new Vector2(0.8f, 0.42f), new Vector2(0.62f, 0.42f), new Vector2(0.56f, 0.34f),
                new Vector2(0.22f, 0.36f), new Vector2(0.18f, 0.48f), new Vector2(0.09f, 0.48f), new Vector2(0f, 0.4f),
            }, 9, (ring, _) => ring is 3 or 4 or 7 ? LidLight : ring == 9 ? Slate : LidGray,
                Matrix4x4.identity, Vector3.one, 0f);
            m.Rotate(Quaternion.Euler(-42f, 0f, 0f) * Quaternion.Euler(0f, 10f, 0f));
        }

        // ─── 봉지와 종이 ─────────────────────────────────────────────────────

        private static void Packet(LowPolyModel m, Color color, Action<LowPolyModel> symbol)
        {
            float[] xs = { -0.8f, -0.45f, 0f, 0.45f, 0.8f };
            float[] ys = { -0.9f, -0.5f, 0f, 0.5f, 0.9f };
            Vector3 Point(int x, int y, float side)
            {
                bool edge = x == 0 || x == xs.Length - 1 || y == 0 || y == ys.Length - 1;
                float depth = edge ? 0.02f : x == 2 && y == 2 ? 0.3f : 0.23f;
                return new Vector3(xs[x], ys[y], depth * side);
            }

            foreach (float side in new[] { -1f, 1f })
                for (int x = 0; x < xs.Length - 1; x++)
                    for (int y = 0; y < ys.Length - 1; y++)
                        m.Quad(Point(x, y, side), Point(x + 1, y, side), Point(x + 1, y + 1, side), Point(x, y + 1, side),
                            color, new Vector3(0f, 0f, side));

            // 위아래 압착부와 톱니
            foreach (float end in new[] { -1f, 1f })
            {
                Color seal = Color.Lerp(color, Color.black, 0.2f);
                m.Quad(new Vector3(-0.8f, 0.9f * end, -0.04f), new Vector3(0.8f, 0.9f * end, -0.04f),
                    new Vector3(0.8f, 1.08f * end, -0.04f), new Vector3(-0.8f, 1.08f * end, -0.04f), seal, Vector3.back);
                for (int i = 0; i < 8; i++)
                {
                    float left = -0.8f + i * 0.2f;
                    m.Triangle(new Vector3(left, 1.08f * end, -0.04f), new Vector3(left + 0.2f, 1.08f * end, -0.04f),
                        new Vector3(left + 0.1f, 1.2f * end, -0.04f), seal, Vector3.back);
                }
            }

            // 라벨: 팔각형 판 위에 내용물 그림
            m.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.58f, 0f), new Vector2(0.52f, 0.07f), new Vector2(0f, 0.07f) },
                8, (_, _) => White, At(0f, 0f, -0.3f, -90f, 0f, 0f), Vector3.one, 0f);
            symbol(m);
            m.Rotate(Quaternion.Euler(-12f, 24f, 0f) * Quaternion.Euler(0f, 0f, -22f));
        }

        private static void Tomato(LowPolyModel m)
        {
            var random = new Random(11);
            m.Rock(new Vector3(0f, -0.04f, -0.44f), new Vector3(0.34f, 0.3f, 0.16f), Hex("D7322F"), random, 0.08f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + Mathf.PI / 2f;
                var tip = new Vector3(Mathf.Cos(a) * 0.24f, 0.2f + Mathf.Sin(a) * 0.14f, -0.6f);
                var side = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * 0.07f;
                var root = new Vector3(0f, 0.2f, -0.62f);
                m.Triangle(root + side, tip, root - side, Hex("4C9A34"), Vector3.back);
            }
        }

        private static void Mustard(LowPolyModel m)
        {
            Vector2[] path = { new(-0.36f, -0.26f), new(-0.2f, 0.22f), new(0f, -0.18f), new(0.18f, 0.24f), new(0.36f, -0.12f) };
            var tube = Capsule(1f, 0.085f);
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 delta = path[i + 1] - path[i];
                Vector2 middle = (path[i] + path[i + 1]) * 0.5f;
                var matrix = Matrix4x4.TRS(new Vector3(middle.x, middle.y, -0.45f),
                    Quaternion.FromToRotation(Vector3.up, delta), new Vector3(1f, delta.magnitude + 0.1f, 1f));
                m.Lathe(tube, 6, (_, _) => Hex("F2BE22"), matrix, Vector3.one, 0f);
            }
        }

        // 구멍 난 삼각 치즈 조각
        private static void Cheese(LowPolyModel m)
        {
            Vector3 left = new(-0.36f, -0.02f, -0.46f), right = new(0.36f, -0.02f, -0.46f), back = new(0.2f, 0.28f, -0.4f);
            Vector3 down = new(0f, -0.26f, 0f);
            m.Triangle(left, back, right, Hex("FFDC6B"), Vector3.back);
            m.Quad(left, right, right + down, left + down, Hex("FFB62E"), Vector3.back);
            foreach (var (x, y, radius) in new[] { (-0.18f, -0.13f, 0.07f), (0.06f, -0.19f, 0.05f), (0.22f, -0.1f, 0.06f) })
                m.Lathe(new[] { new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, 0.015f), new Vector2(0f, 0.015f) },
                    7, (_, _) => Hex("D9820F"), At(x, y, -0.46f, -90f, 0f, 0f), Vector3.one, 0f);
        }

        // 끝으로 갈수록 가늘어지는 휜 고추와 꼭지
        private static void Chili(LowPolyModel m)
        {
            Vector2[] path = { new(0.16f, 0.2f), new(0.2f, 0.04f), new(0.1f, -0.14f), new(-0.08f, -0.25f), new(-0.32f, -0.3f) };
            float[] radius = { 0.13f, 0.12f, 0.095f, 0.06f };
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 delta = path[i + 1] - path[i];
                Vector2 middle = (path[i] + path[i + 1]) * 0.5f;
                var matrix = Matrix4x4.TRS(new Vector3(middle.x, middle.y, -0.46f),
                    Quaternion.FromToRotation(Vector3.up, delta), new Vector3(1f, delta.magnitude + 0.1f, 1f));
                m.Lathe(Capsule(1f, radius[i]), 7, (_, _) => Hex("D2202A"), matrix, Vector3.one, 0f);
            }
            m.Rock(new Vector3(0.15f, 0.25f, -0.47f), new Vector3(0.15f, 0.07f, 0.13f), Hex("3F9438"), new Random(5), 0.05f);
            m.Lathe(Capsule(0.2f, 0.035f), 5, (_, _) => Hex("2F7429"), At(0.19f, 0.36f, -0.47f, 0f, 0f, -20f), Vector3.one, 0f);
        }

        private static void Pickle(LowPolyModel m)
        {
            foreach (var (x, y, z) in new[] { (-0.17f, -0.08f, -0.38f), (0.18f, 0.1f, -0.46f) })
            {
                m.Lathe(new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.27f, 0f), new Vector2(0.27f, 0.08f),
                    new Vector2(0.19f, 0.09f), new Vector2(0f, 0.1f),
                }, 9, (ring, _) => ring < 3 ? Hex("3E7D2C") : Hex("B9D86A"),
                    At(x, y, z, -90f, 0f, 0f), Vector3.one, 0f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    m.Rock(new Vector3(x + Mathf.Cos(a) * 0.1f, y + Mathf.Sin(a) * 0.1f, z - 0.11f),
                        new Vector3(0.03f, 0.045f, 0.02f), Hex("EEF2B0"), new Random(i), 0f);
                }
            }
        }

        private static void Receipt(LowPolyModel m)
        {
            const float half = 0.55f;
            float[] ys = { -1.05f, -0.55f, -0.05f, 0.45f, 0.95f };
            float[] zs = { 0.02f, -0.1f, 0.06f, -0.08f, 0.08f };
            for (int i = 0; i < ys.Length - 1; i++)
                m.Quad(new Vector3(-half, ys[i], zs[i]), new Vector3(half, ys[i], zs[i]),
                    new Vector3(half, ys[i + 1], zs[i + 1]), new Vector3(-half, ys[i + 1], zs[i + 1]), White, Vector3.back);

            // 위는 말린 끝, 아래는 뜯긴 톱니
            m.Lathe(Capsule(1.2f, 0.11f), 7, (_, _) => LidLight, At(0f, 1.02f, 0.06f, 0f, 0f, -90f), Vector3.one, 0f);
            for (int i = 0; i < 6; i++)
            {
                float left = -half + i * half / 3f;
                m.Triangle(new Vector3(left, -1.05f, 0.02f), new Vector3(left + half / 3f, -1.05f, 0.02f),
                    new Vector3(left + half / 6f, -1.18f, 0.02f), White, Vector3.back);
            }

            void Line(float x0, float x1, float y, float height, Color color) =>
                m.Quad(new Vector3(x0, y, -0.14f), new Vector3(x1, y, -0.14f),
                    new Vector3(x1, y + height, -0.14f), new Vector3(x0, y + height, -0.14f), color, Vector3.back);

            Line(-0.25f, 0.25f, 0.62f, 0.14f, Slate);
            for (int i = 0; i < 4; i++)
            {
                Line(-0.4f, i % 2 == 0 ? 0.08f : -0.02f, 0.34f - i * 0.22f, 0.07f, Hex("8C8894"));
                Line(0.2f, 0.4f, 0.34f - i * 0.22f, 0.07f, Hex("8C8894"));
            }
            Line(-0.4f, 0.4f, -0.62f, 0.04f, Red);
            float x = -0.36f;
            foreach (float width in new[] { 0.05f, 0.02f, 0.08f, 0.03f, 0.05f, 0.02f, 0.07f, 0.04f })
            {
                Line(x, x + width, -0.94f, 0.22f, Slate);
                x += width + 0.045f;
            }
            m.Rotate(Quaternion.Euler(-10f, 22f, 0f) * Quaternion.Euler(0f, 0f, -14f));
        }

        // ─── 공통 ────────────────────────────────────────────────────────────

        // 두께가 있는 위가 트인 컵의 단면(바깥 아래 → 테두리 → 안쪽 바닥).
        private static Vector2[] Cup(float top, float bottom, float height) => new[]
        {
            new Vector2(0f, 0f), new Vector2(bottom, 0f), new Vector2(top, height),
            new Vector2(top + 0.04f, height + 0.08f), new Vector2(top - 0.07f, height + 0.08f),
            new Vector2(bottom - 0.07f, 0.1f), new Vector2(0f, 0.1f),
        };

        // Y축을 따라 선 캡슐의 단면. 가운데를 고르게 나눠 띠를 칠할 수 있게 한다.
        private static Vector2[] Capsule(float length, float radius, int middle = 3)
        {
            float half = length * 0.5f;
            var points = new List<Vector2> { new(0f, -half), new(radius * 0.7f, -half + radius * 0.3f) };
            for (int i = 0; i <= middle; i++)
                points.Add(new Vector2(radius, Mathf.Lerp(-half + radius, half - radius, i / (float)middle)));
            points.Add(new Vector2(radius * 0.7f, half - radius * 0.3f));
            points.Add(new Vector2(0f, half));
            return points.ToArray();
        }

        private static Matrix4x4 At(float x, float y, float z, float rx, float ry, float rz) =>
            Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), Vector3.one);

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
    }

    /// <summary>색별 삼각형 모음. 꼭짓점을 공유하지 않아 면마다 각지게 보인다.</summary>
    internal sealed class LowPolyModel
    {
        public readonly Dictionary<Color, List<Vector3>> Parts = new();

        /// <summary><paramref name="outward"/> 쪽에서 보이도록 감는 방향을 맞춘다.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(normal, outward) < 0f) (b, c) = (c, b);
            if (!Parts.TryGetValue(color, out var list)) Parts[color] = list = new List<Vector3>();
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 outward)
        {
            Triangle(a, b, c, color, outward);
            Triangle(a, c, d, color, outward);
        }

        /// <summary>
        /// 단면(x=반지름, y=높이)을 Y축으로 돌린다. 단면을 따라가는 방향의 오른쪽이 겉면이므로
        /// 바닥 → 바깥벽 → 테두리 → 안벽 순서로 주면 컵처럼 두께 있는 모양이 된다.
        /// </summary>
        public void Lathe(IReadOnlyList<Vector2> profile, int sides, Func<int, int, Color> color, Matrix4x4 matrix,
            Vector3 scale, float jitter)
        {
            var random = new Random(sides * 31 + profile.Count);
            var points = new Vector3[profile.Count, sides];
            for (int ring = 0; ring < profile.Count; ring++)
                for (int side = 0; side < sides; side++)
                {
                    float angle = (side + 0.5f) * Mathf.PI * 2f / sides;
                    var local = new Vector3(Mathf.Cos(angle) * profile[ring].x, profile[ring].y, Mathf.Sin(angle) * profile[ring].x);
                    if (profile[ring].x > 0f) local += Jitter(random, jitter);
                    points[ring, side] = matrix.MultiplyPoint3x4(Vector3.Scale(local, scale));
                }

            for (int ring = 0; ring < profile.Count - 1; ring++)
            {
                Vector2 step = profile[ring + 1] - profile[ring];
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    float angle = (side + 1f) * Mathf.PI * 2f / sides;
                    var local = new Vector3(Mathf.Cos(angle) * step.y, -step.x, Mathf.Sin(angle) * step.y);
                    // 크기를 눌러도 바깥 방향이 유지되도록 법선은 배율의 역수로 옮긴다.
                    Vector3 outward = matrix.MultiplyVector(new Vector3(local.x / scale.x, local.y / scale.y, local.z / scale.z));
                    Color c = color(ring, side);
                    Triangle(points[ring, side], points[ring, next], points[ring + 1, next], c, outward);
                    Triangle(points[ring, side], points[ring + 1, next], points[ring + 1, side], c, outward);
                }
            }
        }

        /// <summary>울퉁불퉁한 다면체(팝콘알, 옥수수알, 토마토).</summary>
        public void Rock(Vector3 center, Vector3 radius, Color color, Random random, float jitter)
        {
            const float t = 1.618f;
            Vector3[] v =
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
                new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int i = 0; i < v.Length; i++)
                v[i] = center + Vector3.Scale(v[i].normalized * (1f + ((float)random.NextDouble() - 0.5f) * jitter * 2f), radius);
            for (int i = 0; i < f.Length; i += 3)
                Triangle(v[f[i]], v[f[i + 1]], v[f[i + 2]], color, (v[f[i]] + v[f[i + 1]] + v[f[i + 2]]) / 3f - center);
        }

        public void Rotate(Quaternion rotation)
        {
            foreach (var list in Parts.Values)
                for (int i = 0; i < list.Count; i++)
                    list[i] = rotation * list[i];
        }

        private static Vector3 Jitter(Random random, float amount) => new Vector3(
            (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * (amount * 2f);
    }
}
