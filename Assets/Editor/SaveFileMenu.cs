using CinemaRush.Core;
using UnityEditor;
using UnityEngine;

namespace CinemaRush.EditorTools
{
    /// <summary>시험하면서 쌓인 세이브를 지우거나 열어 보는 메뉴.</summary>
    public static class SaveFileMenu
    {
        [MenuItem("CinemaRush/Save/Delete All Saves")]
        private static void Delete()
        {
            SaveSystem.DeleteAll();
            Debug.Log($"세이브를 모두 지웠습니다: {Application.persistentDataPath}");
        }

        [MenuItem("CinemaRush/Save/Show Save Folder")]
        private static void Show() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
