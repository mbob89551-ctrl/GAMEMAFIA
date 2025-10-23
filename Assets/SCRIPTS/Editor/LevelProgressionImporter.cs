// =======================================================
// LevelProgressionImporter — окно редактора для быстрой загрузки таблицы.
// Что делает:
// 1) Вставляешь текст таблицы (как прислал): "уровень / требуемый опыт / золото" построчно.
// 2) Нажимаешь "Parse & Apply" — данные записываются в выбранный LevelProgression.
//
// Формат:
// - Колонки: Level, XPForLevel, GoldReward (в таком порядке).
// - Разделители: табы, точки с запятой или пробелы — всё ок.
// - Числа могут быть с запятыми-разделителями (1,000,000) — парсер чистит.
// - Строки-заголовки игнорируются, т.к. по первой колонке берём только те, где level — число.
//
// Правило по атрибут-поинтам зашито:
//  - обычный уровень: +1
//  - каждый 5-й (5/10/15/20/...): +3
// =======================================================
#if UNITY_EDITOR
using System;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PandaMafia.Data.Progression;

public class LevelProgressionImporter : EditorWindow
{
    private LevelProgression targetAsset;
    private string pastedTable = "";

    [MenuItem("PandaMafia/Progression/Level Table Importer")]
    public static void ShowWindow()
    {
        GetWindow<LevelProgressionImporter>("Level Importer");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Target LevelProgression Asset", EditorStyles.boldLabel);
        targetAsset = (LevelProgression)EditorGUILayout.ObjectField(targetAsset, typeof(LevelProgression), false);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Paste table: Level \\t XPForLevel \\t GoldReward", EditorStyles.boldLabel);

        var style = new GUIStyle(EditorStyles.textArea) { wordWrap = false };
        pastedTable = EditorGUILayout.TextArea(pastedTable, style, GUILayout.MinHeight(260));

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(targetAsset == null || string.IsNullOrWhiteSpace(pastedTable)))
        {
            if (GUILayout.Button("Parse & Apply"))
            {
                ParseAndApply();
            }
        }
    }

    private void ParseAndApply()
    {
        try
        {
            var lines = pastedTable.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            Undo.RecordObject(targetAsset, "Import Level Table");
            targetAsset.levels.Clear();

            var ci = CultureInfo.InvariantCulture;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                // Разделяем по таб/; / пробелам
                var parts = line.Split(new[] { '\t', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;

                // Первая колонка должна быть числом уровня — иначе это заголовок/мусор -> пропускаем
                if (!long.TryParse(Clean(parts[0]), NumberStyles.Integer, ci, out var levelLong))
                    continue;

                // XP за уровень (инкремент)
                if (!long.TryParse(Clean(parts[1]), NumberStyles.Integer, ci, out var xpForLevel))
                    continue;

                // GoldReward (необязательная 3-я колонка)
                long gold = 0;
                if (parts.Length >= 3)
                    long.TryParse(Clean(parts[2]), NumberStyles.Integer, ci, out gold);

                int level = (int)Mathf.Clamp((int)levelLong, 1, int.MaxValue);

                // Правило атрибут-поинтов: обычный +1, каждый 5-й +3
                int attrPoints = LevelProgression.GetDefaultAttributePointsForLevel(level);

                targetAsset.levels.Add(new LevelProgression.LevelEntry
                {
                    level           = level,
                    xpForLevel      = xpForLevel,
                    goldReward      = gold,
                    attributePoints = attrPoints
                });
            }

            // Сортируем на всякий случай
            targetAsset.levels = targetAsset.levels.OrderBy(e => e.level).ToList();

            EditorUtility.SetDirty(targetAsset);
            AssetDatabase.SaveAssets();

            Debug.Log($"LevelProgressionImporter: Imported {targetAsset.levels.Count} levels into {targetAsset.name}");
        }
        catch (Exception ex)
        {
            Debug.LogError("Import failed: " + ex.Message);
        }
    }

    private static string Clean(string s)
    {
        // Удаляем пробелы в середине числа и запятые-разделители
        // Примеры: "1,000,000" -> "1000000", "10 000" -> "10000"
        return s.Replace(",", "").Replace(" ", "");
    }
}
#endif
