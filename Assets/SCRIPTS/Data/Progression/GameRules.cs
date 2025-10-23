// =======================================================
// GameRules — глобальные правила игры, НЕ зависящие от уровней/атрибутов.
// Тут лежат:
//  - Порог здоровья для допуска в PvP (у тебя 80%)
//  - Реген жизней (сколько и как часто; у тебя 1 жизнь / 4 минуты)
//  - (опционально) Энергия: максимум и реген, если используем
//
// Почему отдельным SO:
//  - Все дизайнерские цифры в одном месте, без хардкода.
//  - UI/логика просто читают значения отсюда.
// =======================================================
using UnityEngine;

namespace PandaMafia.Data.Progression
{
    [CreateAssetMenu(
        fileName = "GameRules",
        menuName = "PandaMafia/Progression/GameRules")]
    public class GameRules : ScriptableObject
    {
        [Header("PvP допуск")]
        [Tooltip("Минимальная доля здоровья для входа в PvP. 0.8 = 80%.")]
        [Range(0f, 1f)] public float pvpMinHealthPercent = 0.80f;

        [Header("Реген жизней (HP)")]
        [Tooltip("Сколько 'жизней' восстанавливается за один тик.")]
        [Min(0)] public int hpRecoveryPerTick = 1;

        [Tooltip("Интервал между тиками регена жизней (в минутах).")]
        [Min(0f)] public float hpRecoveryIntervalMinutes = 1f; // по ТЗ: 1 жизнь / 4 минуты

        [Tooltip("Максимум 'жизней' героя. Если используете понятие 'жизни' как целые единицы.")]
        [Min(1)] public int maxLives = 100; // можно выставить реальный максимум под проект

        [Header("Энергия (если используем)")]
        [Tooltip("Максимум энергии, которая тратится на PVE и т.п.")]
        [Min(0)] public int maxEnergy = 100;

        [Tooltip("Сколько энергии восстанавливается за тик.")]
        [Min(0)] public int energyRecoveryPerTick = 1;

        [Tooltip("Интервал между тиками регена энергии (в минутах).")]
        [Min(0f)] public float energyRecoveryIntervalMinutes = 5f;

        // ---------- Удобные методы для логики/UI ----------

        /// <summary>
        /// Можно ли идти в PvP при текущем здоровье (HP) и максимуме (MaxHP)?
        /// </summary>
        public bool CanEnterPvP(int currentHp, int maxHp)
        {
            if (maxHp <= 0) return false;
            float frac = (float)currentHp / maxHp;
            return frac >= pvpMinHealthPercent;
        }

        /// <summary>
        /// Сколько жизней восстановится за заданное количество минут (целыми тиками).
        /// </summary>
        public int GetRecoveredLives(float minutesElapsed)
        {
            if (hpRecoveryIntervalMinutes <= 0f || hpRecoveryPerTick <= 0) return 0;
            int ticks = Mathf.FloorToInt(minutesElapsed / hpRecoveryIntervalMinutes);
            return Mathf.Max(0, ticks * hpRecoveryPerTick);
        }

        /// <summary>
        /// Сколько энергии восстановится за заданное количество минут (целыми тиками).
        /// </summary>
        public int GetRecoveredEnergy(float minutesElapsed)
        {
            if (energyRecoveryIntervalMinutes <= 0f || energyRecoveryPerTick <= 0) return 0;
            int ticks = Mathf.FloorToInt(minutesElapsed / energyRecoveryIntervalMinutes);
            return Mathf.Max(0, ticks * energyRecoveryPerTick);
        }
    }
}
