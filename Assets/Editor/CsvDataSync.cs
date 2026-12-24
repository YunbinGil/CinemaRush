using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CinemaRush.Data;
using UnityEditor;
using UnityEngine;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 가격·재고 수치를 <c>docs/data</c>의 CSV로 고치고 에셋에 반영한다. 행은 id로 찾고, 이름 열은 보기용이라 읽지 않는다.
    /// 한 줄이라도 잘못되면 아무것도 바꾸지 않는다. 에셋을 인스펙터에서 고쳤다면 내보내기로 CSV를 맞춘다.
    /// </summary>
    public static class CsvDataSync
    {
        private const string MenuFile = "menu_prices.csv";
        private const string StockFile = "stock.csv";
        private const string MenuKind = "단품";
        private const string ComboKind = "콤보";

        private static readonly string[] MenuHeader = { "구분", "id", "이름", "가격" };
        private static readonly string[] StockHeader = { "id", "이름", "구매단위", "초기재고", "구매가격" };

        public static string DefaultFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "data"));

        [MenuItem("CinemaRush/데이터/CSV에서 가져오기")]
        private static void ImportMenu() => Debug.Log(Import(DefaultFolder));

        [MenuItem("CinemaRush/데이터/현재 값을 CSV로 내보내기")]
        private static void ExportMenu()
        {
            if (File.Exists(Path.Combine(DefaultFolder, MenuFile)) && !EditorUtility.DisplayDialog(
                    "CSV 내보내기", "CSV를 지금 에셋 값으로 덮어씁니다. CSV에서 고치고 아직 가져오지 않은 값은 사라집니다.",
                    "덮어쓰기", "취소")) return;
            Debug.Log(Export(DefaultFolder));
        }

        public static string Export(string folder)
        {
            Directory.CreateDirectory(folder);

            var menus = new List<string[]> { MenuHeader };
            foreach (var menu in Load<MenuItemData>())
                menus.Add(new[] { MenuKind, menu.Id, menu.DisplayName, menu.Price.ToString() });
            foreach (var combo in Load<ComboData>())
                menus.Add(new[] { ComboKind, combo.Id, combo.DisplayName, combo.Price.ToString() });
            Write(Path.Combine(folder, MenuFile), menus);

            var stock = new List<string[]> { StockHeader };
            foreach (var settings in Load<StockSettings>())
                foreach (var entry in settings.Entries)
                    stock.Add(new[]
                    {
                        entry.Item.Id, entry.Item.DisplayName, entry.PurchaseUnit.ToString(),
                        entry.InitialStock.ToString(), entry.PurchasePrice.ToString()
                    });
            Write(Path.Combine(folder, StockFile), stock);

            return $"CSV 내보내기: 메뉴 {menus.Count - 1}줄, 재고 {stock.Count - 1}줄 → {folder}";
        }

        public static string Import(string folder)
        {
            var errors = new List<string>();
            var changes = new List<string>();
            var edited = new Dictionary<UnityEngine.Object, SerializedObject>();

            SerializedObject Edit(UnityEngine.Object asset)
            {
                if (!edited.TryGetValue(asset, out var serialized)) edited[asset] = serialized = new SerializedObject(asset);
                return serialized;
            }

            void Set(SerializedProperty property, string text, int min, string label, string where)
            {
                if (!int.TryParse(text, NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out int value) || value < min)
                {
                    errors.Add($"{where}: {label} 값이 잘못됨 '{text}' ({min} 이상의 정수)");
                    return;
                }
                if (property.intValue == value) return;
                changes.Add($"{where}: {label} {property.intValue} → {value}");
                property.intValue = value;
            }

            var menus = Load<MenuItemData>().ToDictionary(menu => (MenuKind, menu.Id), menu => (UnityEngine.Object)menu);
            foreach (var combo in Load<ComboData>()) menus[(ComboKind, combo.Id)] = combo;

            var seen = new HashSet<string>();
            foreach (var (cells, where) in Read(Path.Combine(folder, MenuFile), MenuHeader, errors))
            {
                if (!seen.Add(cells[0] + "/" + cells[1])) errors.Add($"{where}: 같은 id가 두 번 있음 '{cells[1]}'");
                else if (!menus.TryGetValue((cells[0], cells[1]), out var menu)) errors.Add($"{where}: 없는 메뉴 '{cells[0]} {cells[1]}'");
                else Set(Edit(menu).FindProperty("price"), cells[3], 0, "가격", where);
            }

            var entries = new Dictionary<string, (StockSettings settings, int index)>();
            foreach (var settings in Load<StockSettings>())
                for (int i = 0; i < settings.Entries.Length; i++)
                    entries[settings.Entries[i].Item.Id] = (settings, i);

            seen.Clear();
            foreach (var (cells, where) in Read(Path.Combine(folder, StockFile), StockHeader, errors))
            {
                if (!seen.Add(cells[0])) errors.Add($"{where}: 같은 id가 두 번 있음 '{cells[0]}'");
                else if (!entries.TryGetValue(cells[0], out var found)) errors.Add($"{where}: 재고 설정에 없는 품목 '{cells[0]}'");
                else
                {
                    var entry = Edit(found.settings).FindProperty("entries").GetArrayElementAtIndex(found.index);
                    Set(entry.FindPropertyRelative("purchaseUnit"), cells[2], 1, "구매단위", where);
                    Set(entry.FindPropertyRelative("initialStock"), cells[3], 0, "초기재고", where);
                    Set(entry.FindPropertyRelative("purchasePrice"), cells[4], 0, "구매가격", where);
                }
            }

            if (errors.Count > 0)
            {
                string failed = "CSV 가져오기 실패, 아무것도 바꾸지 않았습니다.\n" + string.Join("\n", errors);
                Debug.LogError(failed);
                return failed;
            }

            foreach (var pair in edited)
                if (pair.Value.ApplyModifiedProperties()) AssetDatabase.SaveAssetIfDirty(pair.Key);

            return changes.Count == 0
                ? "CSV 가져오기: 바뀐 값이 없습니다."
                : $"CSV 가져오기: {changes.Count}개 변경\n" + string.Join("\n", changes);
        }

        private static IEnumerable<T> Load<T>() where T : UnityEngine.Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets/Data" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>);

        // 엑셀이 한글을 깨뜨리지 않도록 BOM을 붙인 UTF-8로 쓴다.
        private static void Write(string path, List<string[]> rows)
        {
            var text = new StringBuilder();
            foreach (var row in rows)
                text.Append(string.Join(",", row.Select(Quote))).Append("\r\n");
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
        }

        private static string Quote(string cell) =>
            cell.IndexOfAny(new[] { ',', '"' }) < 0 ? cell : $"\"{cell.Replace("\"", "\"\"")}\"";

        /// <summary>머리글을 뺀 줄을 돌려준다. 엑셀에서 열어 둔 파일도 읽는다.</summary>
        private static List<(string[] cells, string where)> Read(string path, string[] header, List<string> errors)
        {
            var rows = new List<(string[], string)>();
            string name = Path.GetFileName(path);
            if (!File.Exists(path))
            {
                errors.Add($"{name}: 파일이 없습니다. 먼저 내보내기를 실행하세요.");
                return rows;
            }

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            string line;
            for (int number = 1; (line = reader.ReadLine()) != null; number++)
            {
                var cells = Split(line);
                if (cells.All(string.IsNullOrEmpty)) continue;
                // 머리글은 한글이라 엑셀이 다른 인코딩으로 저장하면 깨진다. 열 수만 확인한다.
                if (cells.Length < header.Length) errors.Add($"{name} {number}행: 열이 {header.Length}개여야 함");
                else if (number > 1) rows.Add((cells, $"{name} {number}행"));
            }
            return rows;
        }

        private static string[] Split(string line)
        {
            var cells = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"' && quoted && i + 1 < line.Length && line[i + 1] == '"') cell.Append(line[++i]);
                else if (c == '"') quoted = !quoted;
                else if (c == ',' && !quoted)
                {
                    cells.Add(cell.ToString().Trim());
                    cell.Clear();
                }
                else cell.Append(c);
            }
            cells.Add(cell.ToString().Trim());
            return cells.ToArray();
        }
    }
}
