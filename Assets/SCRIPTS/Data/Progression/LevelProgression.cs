// =======================================================
// LevelProgression — таблица уровней героя.
// Храним ИНКРЕМЕНТАЛЬНЫЙ XP "за уровень" (как в твоей таблице),
// награду золотом за взятие уровня и атрибут-поинты.
//
// Важно: накопительный XP (TOTAL до уровня) считаем методом,
// чтобы UI/логика могли легко получить и "xp до след. уровня",
// и "сколько всего накоплено".
// =======================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PandaMafia.Data.Progression
{
    [CreateAssetMenu(
        fileName = "LevelProgression",
        menuName = "PandaMafia/Progression/LevelProgression")]
    public class LevelProgression : ScriptableObject
    {
        [Serializable]
        public struct LevelEntry
        {
            [Min(1)] public int level;            // Номер уровня (1..N)
            [Min(0)] public long xpForLevel;      // Сколько XP нужно c предыдущего уровня на этот (инкремент)
            [Min(0)] public long goldReward;      // Сколько золота выдать при достижении уровня
            [Min(0)] public int attributePoints;  // Сколько атрибут-поинтов дать при достижении уровня
        }

        [Tooltip("Заполняем по возрастанию уровней. xpForLevel — как в твоей таблице ('Требуемый опыт').")]
        public List<LevelEntry> levels = new();

        /// <summary>
        /// Накопительный XP (TOTAL) для достижения targetLevel.
        /// Пример: targetLevel=1 вернёт xpForLevel(level=1).
        /// </summary>
        public long GetTotalXpToReachLevel(int targetLevel)
        {
            long total = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].level <= targetLevel)
                    total += levels[i].xpForLevel;
                else
                    break;
            }
            return total;
        }

        /// <summary> Возвращает запись уровня; если нет — false. </summary>
        public bool TryGetLevel(int level, out LevelEntry entry)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].level == level)
                {
                    entry = levels[i];
                    return true;
                }
            }
            entry = default;
            return false;
        }

        /// <summary>
        /// Правило по умолчанию для поинтов атрибутов:
        /// обычный уровень = +1, каждый 5-й = +3.
        /// (Метод-справочник; сам список levels хранит уже посчитанные значения).
        /// </summary>
        public static int GetDefaultAttributePointsForLevel(int level)
            => (level % 5 == 0) ? 3 : 1;
    }
}
