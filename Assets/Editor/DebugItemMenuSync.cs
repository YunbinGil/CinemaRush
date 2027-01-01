using System.Collections.Generic;
using System.Linq;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 디버그 패널 「아이템 스폰」의 버튼을 아이템 에셋에 맞춘다. 손에 들 수 있는 아이템(<see cref="ItemData.Prefab"/>에
    /// <see cref="ItemPickup"/>이 있는 것)의 버튼이 없으면 씬에 만들고, 지워진 아이템의 버튼은 없앤다.
    /// 「재고 조정」의 품목 버튼도 재고 설정(<see cref="StockSettings"/>)의 품목에 맞춘다.
    /// 아이템 에셋·프리팹이 바뀌거나 씬을 열면 자동으로 돈다. 씬은 저장하지 않으므로 로그가 뜨면 저장한다.
    /// </summary>
    internal sealed class DebugItemMenuSync : AssetPostprocessor
    {
        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorSceneManager.sceneOpened += (_, _) => Schedule();
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) Schedule();
            };
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved,
            string[] movedFrom, bool didDomainReload)
        {
            if (didDomainReload || imported.Concat(deleted).Concat(moved).Any(IsItemFile)) Schedule();
        }

        private static bool IsItemFile(string path) => path.EndsWith(".asset") || path.EndsWith(".prefab");

        // 임포트 도중에 씬을 건드리지 않도록 다음 에디터 틱에 한 번만 돌린다.
        private static void Schedule()
        {
            EditorApplication.delayCall -= Sync;
            EditorApplication.delayCall += Sync;
        }

        [MenuItem("CinemaRush/디버그 패널 아이템 목록 맞추기")]
        private static void Sync()
        {
            // 플레이 중에 만든 오브젝트는 사라지고, 컴파일이 깨진 상태에서는 프리팹을 제대로 읽지 못한다.
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.scriptCompilationFailed) return;

            SyncSpawnButtons();
            SyncStockButtons();
        }

        private static void SyncSpawnButtons()
        {
            var spawner = Object.FindAnyObjectByType<DebugItemSpawner>(FindObjectsInactive.Include);
            if (spawner == null) return;
            if (spawner.Content == null || spawner.ButtonTemplate == null)
            {
                Debug.LogWarning("DebugItemSpawner의 Content나 Toggle Button이 비어 있어 아이템 버튼을 만들 수 없습니다.", spawner);
                return;
            }

            var serialized = new SerializedObject(spawner);
            var entries = serialized.FindProperty("entries");
            var listed = new HashSet<(GameObject prefab, bool filled)>();
            var added = new List<string>();
            int removed = 0;

            // 아이템이 지워졌거나 제외됐거나 버튼이 없어진 항목은 뺀다.
            for (int i = entries.arraySize - 1; i >= 0; i--)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                var button = entry.FindPropertyRelative("button").objectReferenceValue as Button;
                var item = entry.FindPropertyRelative("item").objectReferenceValue as ItemData;
                if (button != null && item != null && IsHoldable(item.Prefab) && !spawner.IsExcluded(item))
                {
                    listed.Add((item.Prefab, entry.FindPropertyRelative("filled").boolValue));
                    continue;
                }
                if (button != null) Undo.DestroyObjectImmediate(button.gameObject);
                entries.DeleteArrayElementAtIndex(i);
                removed++;
            }

            foreach (var (item, filled, label) in Wanted())
            {
                if (spawner.IsExcluded(item) || listed.Contains((item.Prefab, filled))) continue;

                var entry = entries.GetArrayElementAtIndex(entries.arraySize++);
                string name = item.name + (filled ? "Filled" : "") + "Button";
                entry.FindPropertyRelative("button").objectReferenceValue = CreateButton(spawner, name, label);
                entry.FindPropertyRelative("item").objectReferenceValue = item;
                entry.FindPropertyRelative("filled").boolValue = filled;
                added.Add(label);
            }

            if (added.Count == 0 && removed == 0) return;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
            Debug.Log($"디버그 패널 아이템 목록: {added.Count}개 추가({string.Join(", ", added)}), {removed}개 제거. 씬을 저장하세요.", spawner);
        }

        private static void SyncStockButtons()
        {
            var adjuster = Object.FindAnyObjectByType<DebugStockAdjuster>(FindObjectsInactive.Include);
            var manager = Object.FindAnyObjectByType<StockManager>(FindObjectsInactive.Include);
            if (adjuster == null || manager == null || adjuster.Content == null || adjuster.ButtonTemplate == null) return;

            var settings = new SerializedObject(manager).FindProperty("settings").objectReferenceValue as StockSettings;
            if (settings == null || settings.Entries == null) return;

            var wanted = settings.Entries.Select(entry => entry.Item).Where(item => item != null).Distinct().ToList();
            var listed = new HashSet<ItemData>();
            var added = new List<string>();
            int removed = 0;

            foreach (var button in adjuster.Content.GetComponentsInChildren<DebugStockButton>(true))
            {
                if (button.Item != null && wanted.Contains(button.Item) && listed.Add(button.Item)) continue;
                Undo.DestroyObjectImmediate(button.gameObject);
                removed++;
            }

            foreach (var item in wanted)
            {
                if (listed.Contains(item)) continue;
                var button = Object.Instantiate(adjuster.ButtonTemplate, adjuster.Content, false);
                button.name = item.name + "StockButton";
                button.gameObject.SetActive(true);
                var serialized = new SerializedObject(button);
                serialized.FindProperty("item").objectReferenceValue = item;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var label = (TMP_Text)serialized.FindProperty("label").objectReferenceValue;
                label.text = item.DisplayName;
                Undo.RegisterCreatedObjectUndo(button.gameObject, "디버그 재고 버튼 추가");
                added.Add(item.DisplayName);
            }

            if (added.Count == 0 && removed == 0) return;
            EditorSceneManager.MarkSceneDirty(adjuster.gameObject.scene);
            Debug.Log($"디버그 패널 재고 목록: {added.Count}개 추가({string.Join(", ", added)}), {removed}개 제거. 씬을 저장하세요.", adjuster);
        }

        // 프리팹마다 버튼 하나(채울 수 있는 것은 채운 것까지 둘). 채워진 품목(팝콘, 탄산)은 원본과 프리팹이 같아 따로 세지 않는다.
        private static IEnumerable<(ItemData item, bool filled, string label)> Wanted()
        {
            var items = AssetDatabase.FindAssets("t:ItemData")
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .OrderBy(path => path)
                .Select(path => AssetDatabase.LoadAssetAtPath<ItemData>(path))
                .Where(item => item != null && IsHoldable(item.Prefab));

            foreach (var group in items.GroupBy(item => item.Prefab))
            {
                var prefab = group.Key;
                var own = prefab.GetComponent<ItemPickup>().Item;
                var item = group.Contains(own) ? own : group.First();
                yield return (item, false, item.DisplayName);

                if (prefab.TryGetComponent(out SodaCup cup) && !cup.HasLid)
                    yield return (item, true, $"뚜껑 덮은 {item.DisplayName}");
                else if (prefab.TryGetComponent(out CornCup _) || prefab.TryGetComponent(out PopcornBucket _))
                    yield return (item, true, $"가득 찬 {item.DisplayName}");
            }
        }

        private static bool IsHoldable(GameObject prefab) => prefab != null && prefab.TryGetComponent(out ItemPickup _);

        // 「아이템 스폰」 버튼을 베껴 스타일을 맞춘다.
        private static Button CreateButton(DebugItemSpawner spawner, string name, string label)
        {
            var copy = Object.Instantiate(spawner.ButtonTemplate.gameObject, spawner.Content, false);
            copy.name = name;
            foreach (var mesh in copy.GetComponentsInChildren<TMP_SubMeshUI>(true)) Object.DestroyImmediate(mesh.gameObject);
            copy.GetComponentInChildren<TMP_Text>(true).text = label;
            Undo.RegisterCreatedObjectUndo(copy, "디버그 아이템 버튼 추가");
            return copy.GetComponent<Button>();
        }
    }
}
