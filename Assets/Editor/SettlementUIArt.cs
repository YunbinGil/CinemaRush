using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 정산 화면의 로우폴리 그림. 3D 모델을 만들어 <see cref="ItemIconBaker"/>의 카메라로 찍은 PNG다.
    /// 영수증·메모지·프린터 입구는 모델 좌표를 화면 픽셀(y 위)로 잡아 두 배 크기로 찍는다. 글씨가 올라가는 면은
    /// 정면을 향하게 두고, 두께는 뒷면을 오른쪽 아래로 밀어 옆면이 보이게 한다.
    /// </summary>
    internal static class SettlementUIArt
    {
        internal const float TeethHeight = 18f;                 // 영수증 아래 톱니가 차지하는 높이
        internal const float SheetPad = 16f;                    // 영수증 그림이 종이 칸의 옆·아래로 나가는 폭
        internal const float MemoWidth = 164f, MemoHeight = 126f;
        internal const float MouthWidth = 542f, MouthHeight = 40f;
        private const int Scale = 2;

        // ── 그림 ─────────────────────────────────────────────────

        /// <summary>영수증 종이. 높이가 날마다 조금씩 달라지므로 말린 끝과 톱니는 9-slice 아래 테두리로 둔다.</summary>
        internal static Sprite Receipt(string path, float width, float height)
        {
            var view = new Rect(-SheetPad, -SheetPad, width + SheetPad * 2f, height + SheetPad);
            byte[] png = Shoot(ReceiptModel(width, height), view, new Color32(0xf6, 0xf1, 0xe4, 0xff));
            float bottom = (SheetPad + TeethHeight + 94f) * Scale;
            return Save(path, png, new Vector4(0f, bottom, 0f, 0f), TextureImporterCompression.CompressedHQ);
        }

        /// <summary>귀퉁이가 접힌 메모지. 흰색에 가깝게 찍고 색은 Image에서 곱한다.</summary>
        internal static Sprite Memo(string path, int seed) => Save(path,
            Shoot(MemoModel(seed), new Rect(0f, 0f, MemoWidth, MemoHeight), new Color(0.965f, 0.965f, 0.965f)));

        internal const float CardWidth = 200f, CardHeight = 400f;
        internal const float PocketWidth = 214f, PocketHeight = 66f;

        /// <summary>출근 카드. 윗모서리를 잘라 낸 두꺼운 종이. 흰색에 가깝게 찍고 색은 Image에서 곱한다.</summary>
        internal static Sprite TimeCard(string path) => Save(path,
            Shoot(TimeCardModel(), new Rect(0f, 0f, CardWidth, CardHeight), new Color(0.965f, 0.965f, 0.965f)));

        /// <summary>카드 아랫부분을 가리는 꽂이 주머니.</summary>
        internal static Sprite CardPocket(string path) => Save(path,
            Shoot(PocketModel(), new Rect(0f, 0f, PocketWidth, PocketHeight), new Color32(0x56, 0x60, 0x76, 0xff)));

        private static LowPolyModel TimeCardModel()
        {
            var model = new LowPolyModel();
            var random = new Random(5);
            var paper = new Color(0.8f, 0.8f, 0.8f);
            const float right = CardWidth - 6f, bottom = 6f, cut = 22f;
            var xs = new[] { 0f, right * 0.34f, right * 0.67f, right };
            var ys = new[] { bottom, 140f, 270f, CardHeight - cut };
            var grid = new Vector3[xs.Length, ys.Length];
            for (int i = 0; i < xs.Length; i++)
                for (int j = 0; j < ys.Length; j++)
                {
                    bool side = i == 0 || i == xs.Length - 1, end = j == 0 || j == ys.Length - 1;
                    float x = xs[i] + (side ? 0f : Wobble(random, 18f));
                    float y = ys[j] + (end ? 0f : Wobble(random, 26f));
                    grid[i, j] = new Vector3(x, y, side || end ? 0f : Wobble(random, 6f));
                }
            for (int i = 0; i < xs.Length - 1; i++)
                for (int j = 0; j < ys.Length - 1; j++)
                    Facets(model, paper, random, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);

            // 모서리를 자른 머리.
            Vector3 topLeft = new(cut, CardHeight, 0f), topRight = new(right - cut, CardHeight, 0f);
            var row = ys.Length - 1;
            Front(model, paper, grid[0, row], grid[1, row], topLeft);
            Front(model, paper, topLeft, grid[1, row], grid[2, row]);
            Front(model, paper, topLeft, grid[2, row], topRight);
            Front(model, paper, topRight, grid[2, row], grid[3, row]);

            var outline = new List<Vector3> { grid[0, 0], grid[1, 0], grid[2, 0], grid[3, 0], grid[3, 1], grid[3, 2],
                grid[3, 3], topRight, topLeft, grid[0, 3], grid[0, 2], grid[0, 1] };
            Sides(model, new Color(0.55f, 0.55f, 0.55f), outline, new Vector3(6f, -6f, 6f));
            return model;
        }

        private static LowPolyModel PocketModel()
        {
            var model = new LowPolyModel();
            var random = new Random(8);
            var metal = new Color(0.8f, 0.8f, 0.8f);
            const float right = PocketWidth - 6f, bottom = 8f, lip = PocketHeight - 12f;
            var xs = new[] { 0f, right * 0.5f, right };
            for (int i = 0; i < xs.Length - 1; i++)
            {
                Facets(model, metal, random, new Vector3(xs[i], bottom, 0f), new Vector3(xs[i + 1], bottom, 0f),
                    new Vector3(xs[i + 1], lip, 0f), new Vector3(xs[i], lip, 0f));
                // 앞으로 젖힌 주머니 입.
                Facets(model, metal, random, new Vector3(xs[i], lip, -10f), new Vector3(xs[i + 1], lip, -10f),
                    new Vector3(xs[i + 1], PocketHeight, -2f), new Vector3(xs[i], PocketHeight, -2f));
            }
            var outline = new List<Vector3> { new(0f, bottom, 0f), new(right, bottom, 0f),
                new(right, PocketHeight, 0f), new(0f, PocketHeight, 0f) };
            Sides(model, new Color(0.55f, 0.55f, 0.55f), outline, new Vector3(6f, -8f, 8f));
            return model;
        }

        /// <summary>영수증이 나오는 프린터 입구.</summary>
        internal static Sprite PrinterMouth(string path) => Save(path,
            Shoot(MouthModel(), new Rect(-1f, 0f, MouthWidth, MouthHeight), new Color32(0x56, 0x60, 0x76, 0xff)));

        internal static Sprite Pushpin(string path) => Save(path, ItemIconBaker.Render(PushpinModel()));

        internal static Sprite ExitDoor(string path) => Save(path, ItemIconBaker.Render(ExitModel()));

        internal static Sprite Face(string path, Color skin, bool smile) => Save(path, ItemIconBaker.Render(FaceModel(skin, smile)));

        internal static Sprite Broom(string path) => Save(path, ItemIconBaker.Render(BroomModel()));

        // ── 모델 ─────────────────────────────────────────────────

        // 크게 각진 면, 아래에서 뒤로 말리는 끝, 삐뚤한 톱니, 두께.
        private static LowPolyModel ReceiptModel(float width, float height)
        {
            var model = new LowPolyModel();
            var random = new Random(11);
            var paper = new Color(0.8f, 0.8f, 0.8f);
            const float baseY = TeethHeight;
            float Curl(float y) => y < baseY + 80f ? 24f * Mathf.Pow((baseY + 80f - y) / 80f, 2f) : 0f;

            var xs = new[] { 0f, width * 0.28f, width * 0.52f, width * 0.755f, width };
            var ys = new List<float> { baseY, baseY + 40f, baseY + 86f };
            while (ys[^1] + 200f < height) ys.Add(ys[^1] + 140f);
            ys.Add(height);

            var grid = new Vector3[xs.Length, ys.Count];
            for (int i = 0; i < xs.Length; i++)
                for (int j = 0; j < ys.Count; j++)
                {
                    bool side = i == 0 || i == xs.Length - 1, end = j == 0 || j == ys.Count - 1;
                    float x = xs[i] + Wobble(random, side ? 2.5f : 30f);
                    float y = ys[j] + (end ? 0f : Wobble(random, j < 3 ? 7f : 34f));
                    grid[i, j] = new Vector3(x, y, Curl(y) + (end ? 0f : Wobble(random, 7f)));
                }
            for (int i = 0; i < xs.Length - 1; i++)
                for (int j = 0; j < ys.Count - 1; j++)
                    Facets(model, paper, random, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);

            var outline = new List<Vector3> { grid[0, 0] };
            const int teeth = 20;
            for (int k = 0; k < teeth; k++)
            {
                var left = new Vector3(k == 0 ? grid[0, 0].x : k * width / teeth, baseY + 1.5f, Curl(baseY));
                var right = new Vector3(k == teeth - 1 ? grid[xs.Length - 1, 0].x : (k + 1) * width / teeth, baseY + 1.5f, Curl(baseY));
                var tip = new Vector3((k + 0.5f) * width / teeth + Wobble(random, 3.5f), baseY - 13f + Wobble(random, 3f),
                    Curl(baseY) + (k % 2 == 0 ? 1.5f : -1.5f));
                Front(model, paper, left, tip, right);
                outline.Add(tip);
                outline.Add(right);
            }
            for (int j = 1; j < ys.Count; j++) outline.Add(grid[xs.Length - 1, j]);
            for (int i = xs.Length - 2; i >= 0; i--) outline.Add(grid[i, ys.Count - 1]);
            for (int j = ys.Count - 2; j >= 1; j--) outline.Add(grid[0, j]);
            Sides(model, new Color(0.86f, 0.76f, 0.58f), outline, new Vector3(5f, -4f, 5f));
            return model;
        }

        // 각진 면, 접혀 올라온 오른쪽 아래 귀퉁이와 그 그림자, 두께.
        private static LowPolyModel MemoModel(int seed)
        {
            var model = new LowPolyModel();
            var random = new Random(seed);
            Color paper = new(0.8f, 0.8f, 0.8f), under = new(0.72f, 0.72f, 0.72f);
            Color side = new(0.55f, 0.55f, 0.55f), shade = new(0.62f, 0.62f, 0.62f);
            const float right = MemoWidth - 5f, bottom = 5f, fold = 30f;

            var xs = new[] { 0f, 54f, 107f, right };
            var ys = new[] { bottom, 68f, MemoHeight };
            var grid = new Vector3[xs.Length, ys.Length];
            for (int i = 0; i < xs.Length; i++)
                for (int j = 0; j < ys.Length; j++)
                {
                    bool sideEdge = i == 0 || i == xs.Length - 1, endRow = j == 0 || j == ys.Length - 1;
                    float x = xs[i] + Wobble(random, sideEdge ? 1.2f : 12f);
                    float y = ys[j] + Wobble(random, endRow ? 1.2f : 13f);
                    grid[i, j] = new Vector3(x, Mathf.Min(y, MemoHeight), sideEdge || endRow ? 0f : Wobble(random, 4f));
                }
            grid[2, 1].z = Wobble(random, 3f);
            grid[1, 1].z = -4f;
            grid[1, 0].z = 2.5f;
            grid[2, 2].z = 2.5f;

            Vector3 a = new(right - fold, bottom, 0f), b = new(right, bottom + fold, 0f);
            for (int i = 0; i < xs.Length - 1; i++)
                for (int j = 0; j < ys.Length - 1; j++)
                {
                    Vector3 bl = grid[i, j], br = grid[i + 1, j], tr = grid[i + 1, j + 1], tl = grid[i, j + 1];
                    if (i == xs.Length - 2 && j == 0)
                    {
                        // 접힌 귀퉁이 칸은 br 자리를 잘라 낸다.
                        Front(model, paper, tl, bl, a);
                        Front(model, paper, tl, a, b);
                        Front(model, paper, tl, b, tr);
                    }
                    else Facets(model, paper, random, bl, br, tr, tl);
                }

            var tip = new Vector3(right - fold + 2f, bottom + fold - 2f, -13f);
            Vector3 middle = (a + b) * 0.5f + new Vector3(0f, 0f, -8f);
            var lift = new Vector3(0f, 0f, -6f);
            var down = new Vector3(0f, 0f, -5f);
            Front(model, shade, a + down, b + down, tip + new Vector3(-7f, -3f, 8f));
            Front(model, under, a + lift, middle, tip);
            Front(model, under, middle, b + lift, tip);

            var outline = new List<Vector3>
            {
                grid[0, 0], grid[1, 0], grid[2, 0], a, b, grid[3, 1], grid[3, 2], grid[2, 2], grid[1, 2], grid[0, 2], grid[0, 1],
            };
            Sides(model, side, outline, new Vector3(4f, -4f, 4f));
            return model;
        }

        // 가운데가 볼록한 금속 막대와 종이가 나오는 홈.
        private static LowPolyModel MouthModel()
        {
            var model = new LowPolyModel();
            var random = new Random(5);
            var metal = new Color(0.62f, 0.66f, 0.74f);
            var xs = new[] { 9f, 100f, 216f, 334f, 440f, 527f };
            var rows = new Vector3[3, 6];
            for (int i = 0; i < xs.Length; i++)
            {
                bool cap = i == 0 || i == xs.Length - 1;
                rows[0, i] = new Vector3(xs[i], 6f, 0f);
                rows[1, i] = new Vector3(xs[i] + (cap ? 0f : Wobble(random, 20f)), 25f + (cap ? 0f : Wobble(random, 3f)),
                    -12f + Wobble(random, 4f));
                rows[2, i] = new Vector3(xs[i], MouthHeight, 0f);
            }
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < xs.Length - 1; i++)
                    model.Quad(rows[r, i], rows[r, i + 1], rows[r + 1, i + 1], rows[r + 1, i], metal, Vector3.back);
            Vector3 left = new(0f, 25f, -4f), right = new(536f, 25f, -4f);
            Front(model, metal, rows[0, 0], rows[1, 0], left);
            Front(model, metal, rows[1, 0], rows[2, 0], left);
            Front(model, metal, rows[0, 5], right, rows[1, 5]);
            Front(model, metal, rows[1, 5], right, rows[2, 5]);

            var outline = new List<Vector3>();
            for (int i = 0; i < xs.Length; i++) outline.Add(rows[0, i]);
            outline.Add(right);
            for (int i = xs.Length - 1; i >= 0; i--) outline.Add(rows[2, i]);
            outline.Add(left);
            Sides(model, new Color(0.45f, 0.49f, 0.58f), outline, new Vector3(4f, -6f, 8f));

            model.Quad(new Vector3(34f, 11f, -30f), new Vector3(502f, 11f, -30f), new Vector3(508f, 18f, -30f),
                new Vector3(28f, 18f, -30f), new Color(0.05f, 0.06f, 0.09f), Vector3.back);
            return model;
        }

        // 비스듬히 꽂힌 압정.
        private static LowPolyModel PushpinModel()
        {
            var model = new LowPolyModel();
            Matrix4x4 matrix = Matrix4x4.Rotate(Quaternion.FromToRotation(Vector3.up, new Vector3(-0.42f, 0.62f, -0.66f).normalized));
            Color red = new Color32(0xd2, 0x45, 0x38, 0xff);
            void Turn(Color color, int sides, params Vector2[] profile) =>
                model.Lathe(profile, sides, (_, _) => color, matrix, Vector3.one, 0f);

            Turn(new Color32(0xc4, 0xc9, 0xd4, 0xff), 5, new(0f, -1.25f), new(0.1f, -0.75f), new(0.1f, 0f));
            Turn(red, 8, new(0f, -0.06f), new(0.66f, 0f), new(0.68f, 0.18f), new(0.34f, 0.34f), new(0f, 0.34f));
            Turn(red, 8, new(0.32f, 0.28f), new(0.3f, 0.72f));
            Turn(red, 8, new(0f, 0.68f), new(0.52f, 0.72f), new(0.56f, 1f), new(0.36f, 1.18f), new(0f, 1.2f));
            return model;
        }

        // 열린 문과 밖으로 향한 화살표. 옆면이 보이게 살짝 돌려 둔다.
        private static LowPolyModel ExitModel()
        {
            var model = new LowPolyModel();
            Color frame = new Color32(0xc9, 0xb5, 0x92, 0xff), wood = new Color32(0x9a, 0x5c, 0x32, 0xff);
            Color inset = new Color32(0x7c, 0x47, 0x26, 0xff), inside = new Color32(0x1c, 0x18, 0x24, 0xff);
            Color gold = new Color32(0xf2, 0xc1, 0x4e, 0xff), coral = new Color32(0xee, 0x5f, 0x4e, 0xff);

            Box(model, frame, new Vector3(-0.76f, 0f, 0f), new Vector3(0.14f, 1.1f, 0.24f));
            Box(model, frame, new Vector3(0.72f, 0f, 0f), new Vector3(0.14f, 1.1f, 0.24f));
            Box(model, frame, new Vector3(-0.02f, 0.97f, 0f), new Vector3(0.62f, 0.13f, 0.24f));
            model.Quad(new Vector3(-0.62f, -1.1f, 0.14f), new Vector3(0.58f, -1.1f, 0.14f), new Vector3(0.58f, 0.84f, 0.14f),
                new Vector3(-0.62f, 0.84f, 0.14f), inside, Vector3.back);
            Box(model, wood, new Vector3(-0.02f, -0.13f, 0f), new Vector3(0.6f, 0.97f, 0.08f));
            Box(model, inset, new Vector3(-0.02f, 0.3f, -0.09f), new Vector3(0.4f, 0.34f, 0.02f));
            Box(model, inset, new Vector3(-0.02f, -0.6f, -0.09f), new Vector3(0.4f, 0.34f, 0.02f));
            model.Rock(new Vector3(0.4f, -0.14f, -0.16f), Vector3.one * 0.13f, gold, new Random(2), 0.02f);

            // 문짝과 손잡이를 왼쪽 경첩 기준으로 보는 쪽으로 연다.
            float open = 52f * Mathf.Deg2Rad;
            foreach (Color part in new[] { wood, inset, gold })
            {
                List<Vector3> list = model.Parts[part];
                for (int i = 0; i < list.Count; i++)
                {
                    float x = list[i].x + 0.62f, z = list[i].z;
                    list[i] = new Vector3(-0.62f + x * Mathf.Cos(open) + z * Mathf.Sin(open), list[i].y,
                        z * Mathf.Cos(open) - x * Mathf.Sin(open));
                }
            }

            var arrow = new List<Vector3>
            {
                new(-0.02f, -0.46f, -0.55f), new(0.74f, -0.46f, -0.55f), new(0.74f, -0.88f, -0.55f), new(1.56f, -0.2f, -0.55f),
                new(0.74f, 0.48f, -0.55f), new(0.74f, 0.06f, -0.55f), new(-0.02f, 0.06f, -0.55f),
            };
            model.Quad(arrow[0], arrow[1], arrow[5], arrow[6], coral, Vector3.back);
            Front(model, coral, arrow[2], arrow[3], arrow[4]);
            Sides(model, coral, arrow, new Vector3(0f, 0f, 0.34f));

            model.Rotate(Quaternion.Euler(-12f, 24f, 0f));
            return model;
        }

        // 각진 공에 눈과 입.
        private static LowPolyModel FaceModel(Color skin, bool smile)
        {
            var model = new LowPolyModel();
            var profile = new List<Vector2>();
            for (int i = 0; i <= 5; i++) profile.Add(new Vector2(Mathf.Sin(Mathf.PI * i / 5f), -Mathf.Cos(Mathf.PI * i / 5f)));
            model.Lathe(profile, 9, (_, _) => skin, Matrix4x4.identity, new Vector3(1f, 1f, 0.8f), 0.02f);

            Vector3 OnFace(float x, float y) => new(x, y, -0.8f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y)) - 0.04f);
            var dark = new Color(0.17f, 0.16f, 0.15f);
            var random = new Random(3);
            foreach (float x in new[] { -0.34f, 0.34f })
                model.Rock(OnFace(x, 0.2f), new Vector3(0.13f, 0.17f, 0.09f), dark, random, 0.04f);
            for (int i = 0; i <= 10; i++)
            {
                float angle = (smile ? Mathf.Lerp(215f, 325f, i / 10f) : Mathf.Lerp(48f, 132f, i / 10f)) * Mathf.Deg2Rad;
                float x = (smile ? 0.54f : 0.46f) * Mathf.Cos(angle);
                float y = smile ? 0.1f + 0.54f * Mathf.Sin(angle) : -0.8f + 0.46f * Mathf.Sin(angle);
                model.Rock(OnFace(x, y), Vector3.one * 0.085f, dark, random, 0.02f);
            }
            return model;
        }

        // 아이콘 팩에 없는 빗자루.
        private static LowPolyModel BroomModel()
        {
            var model = new LowPolyModel();
            Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(0f, -0.2f, 0f), Quaternion.Euler(0f, 0f, -38f), Vector3.one);
            void Turn(Color color, int sides, Vector3 scale, params Vector2[] profile) =>
                model.Lathe(profile, sides, (_, _) => color, matrix, scale, 0f);

            Turn(new Color32(0x9c, 0x62, 0x34, 0xff), 6, Vector3.one, new(0f, 0f), new(0.11f, 0f), new(0.11f, 1.8f), new(0f, 1.86f));
            Turn(new Color32(0xe8, 0xb4, 0x4a, 0xff), 9, new Vector3(1f, 1f, 0.45f),
                new(0f, -0.85f), new(0.62f, -0.78f), new(0.26f, 0f), new(0f, 0f));
            Turn(new Color32(0xb8, 0x3a, 0x32, 0xff), 8, new Vector3(1f, 1f, 0.6f),
                new(0f, -0.06f), new(0.31f, -0.06f), new(0.27f, 0.16f), new(0f, 0.16f));
            return model;
        }

        // ── 모델 조각 ─────────────────────────────────────────────

        internal static float Wobble(Random random, float amount) => ((float)random.NextDouble() * 2f - 1f) * amount;

        internal static void Front(LowPolyModel model, Color color, Vector3 a, Vector3 b, Vector3 c) =>
            model.Triangle(a, b, c, color, Vector3.back);

        // 네 점(왼쪽 아래부터 반시계 방향)을 아무 대각선으로나 나눈다.
        internal static void Facets(LowPolyModel model, Color color, Random random, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (random.Next(2) == 0) model.Quad(a, b, c, d, color, Vector3.back);
            else model.Quad(b, c, d, a, color, Vector3.back);
        }

        // 반시계 방향 외곽선을 offset만큼 뒤로 밀어 옆면을 만든다. 보는 쪽을 향한 면만 그려진다.
        internal static void Sides(LowPolyModel model, Color color, IReadOnlyList<Vector3> outline, Vector3 offset)
        {
            for (int i = 0; i < outline.Count; i++)
            {
                Vector3 p = outline[i], q = outline[(i + 1) % outline.Count];
                model.Quad(p, q, q + offset, p + offset, color, new Vector3(q.y - p.y, p.x - q.x, 0f));
            }
        }

        internal static void Box(LowPolyModel model, Color color, Vector3 center, Vector3 half)
        {
            for (int axis = 0; axis < 3; axis++)
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 normal = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    normal[axis] = sign;
                    u[(axis + 1) % 3] = 1f;
                    v[(axis + 2) % 3] = 1f;
                    Vector3 Corner(float i, float j) => center + Vector3.Scale(normal + u * i + v * j, half);
                    model.Quad(Corner(-1f, -1f), Corner(1f, -1f), Corner(1f, 1f), Corner(-1f, 1f), color, normal);
                }
        }

        // ── 찍고 저장하기 ─────────────────────────────────────────

        // view(모델 좌표)를 그대로 화면으로 삼아 두 배 크기로 찍고, 넓은 정면이 front 색이 되도록 밝기를 맞춘다.
        internal static byte[] Shoot(LowPolyModel model, Rect view, Color front)
        {
            int width = Mathf.RoundToInt(view.width * Scale), height = Mathf.RoundToInt(view.height * Scale);
            Scene stage = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var created = new List<Object> { target };
            byte[] png;
            try
            {
                ItemIconBaker.Spawn(stage, model, created);
                Camera camera = ItemIconBaker.CreateCamera(stage);
                camera.targetTexture = target;
                camera.aspect = view.width / view.height;
                camera.orthographicSize = view.height * 0.5f;
                camera.transform.position = new Vector3(view.center.x, view.center.y, -600f);
                camera.farClipPlane = 2000f;
                ItemIconBaker.CreateLight(stage, new Vector3(42f, 38f, 0f), 1.1f, new Color(1f, 0.96f, 0.9f));
                ItemIconBaker.CreateLight(stage, new Vector3(5f, -65f, 0f), 0.35f, new Color(0.82f, 0.86f, 1f));
                ItemIconBaker.CreateLight(stage, new Vector3(-40f, -20f, 0f), 0.25f, Color.white);
                png = ItemIconBaker.Encode(ItemIconBaker.Capture(camera, Color.black),
                    ItemIconBaker.Capture(camera, Color.white), width, height);
            }
            finally
            {
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(stage);
                foreach (Object asset in created) Object.DestroyImmediate(asset);
            }
            return Tone(png, front);
        }

        // 가장 넓은 면의 색(중앙값)이 wanted가 되도록 전체를 곱한다. 조명이 바뀌어도 글씨 뒤 색이 유지된다.
        private static byte[] Tone(byte[] png, Color wanted)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(png);
            Color[] pixels = texture.GetPixels();
            var channels = new[] { new List<float>(), new List<float>(), new List<float>() };
            for (int i = 0; i < pixels.Length; i += 5)
                if (pixels[i].a > 0.99f)
                    for (int c = 0; c < 3; c++) channels[c].Add(pixels[i][c]);
            var gain = new Color(1f, 1f, 1f, 1f);
            for (int c = 0; c < 3; c++)
            {
                channels[c].Sort();
                gain[c] = wanted[c] / channels[c][channels[c].Count / 2];
            }
            for (int i = 0; i < pixels.Length; i++) pixels[i] *= gain;   // PNG로 바꿀 때 1에서 잘린다.
            texture.SetPixels(pixels);
            byte[] toned = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return toned;
        }

        internal static Sprite Save(string path, byte[] png, Vector4 border = default,
            TextureImporterCompression compression = TextureImporterCompression.Uncompressed)
        {
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f * Scale;   // 9-slice 테두리가 화면에서 절반 크기가 된다.
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;                 // 작게 그려도 계단이 지지 않게
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = compression;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
