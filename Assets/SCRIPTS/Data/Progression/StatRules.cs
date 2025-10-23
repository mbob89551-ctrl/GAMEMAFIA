// =======================================================
// StatRules — централизованные ПРАВИЛА для атрибутов героя.
// Никаких данных игрока — только цифры и формулы.
//
// Зачем:
// - UI и логика берут значения отсюда (без хардкода).
// - Баланс правится в Инспекторе.
//
// Наши атрибуты:
//   Strength — переносимый вес
//   Health   — максимум HP (1 очко = +3 HP по ТЗ, можно менять)
//   Stamina  — снижение входящего урона
//   Accuracy — бонус к точности
// =======================================================
using UnityEngine;

namespace PandaMafia.Data.Progression
{
    [CreateAssetMenu(
        fileName = "StatRules",
        menuName = "PandaMafia/Progression/StatRules")]
    public class StatRules : ScriptableObject
    {
        [Header("Health (жизни)")]
        [Tooltip("Сколько HP даёт 1 очко Health.")]
        [Min(0)] public int hpPerHealthPoint = 3;   // из ТЗ: 1 очко = +3 HP

        [Header("Strength (переносимый вес)")]
        [Tooltip("Базовый переносимый вес без очков Strength.")]
        [Min(0f)] public float baseCarryWeight = 10f;

        [Tooltip("Сколько веса добавляет 1 очко Strength.")]
        [Min(0f)] public float carryWeightPerStrength = 2f;

        [Header("Stamina (редукция входящего урона)")]
        [Tooltip("Сколько % снижения урона даёт 1 очко Stamina (0..1 = 0..100%).")]
        [Range(0f, 1f)] public float damageReductionPerStamina = 0.01f;

        [Tooltip("Максимальная суммарная редукция урона (кап).")]
        [Range(0f, 1f)] public float maxDamageReductionCap = 0.8f; // не более 80%

        [Header("Accuracy (точность)")]
        [Tooltip("Плоский бонус к точности за 1 очко Accuracy (абстрактные единицы).")]
        [Min(0f)] public float accuracyPerPoint = 1f;

        // ---------- Утилиты для UI/логики (читаем из SO) ----------

        /// <summary> Итоговый максимум HP по очкам Health. </summary>
        public int GetMaxHp(int healthPoints)
            => Mathf.Max(0, healthPoints) * hpPerHealthPoint;

        /// <summary> Итоговый переносимый вес по очкам Strength. </summary>
        public float GetMaxCarryWeight(int strengthPoints)
            => baseCarryWeight + Mathf.Max(0, strengthPoints) * carryWeightPerStrength;

        /// <summary>
        /// Множитель входящего урона (меньше = лучше).
        /// Пример: 20 очков Stamina при 1%/очко -> 20% редукции => множитель 0.8.
        /// </summary>
        public float GetIncomingDamageMultiplier(int staminaPoints)
        {
            float reduction = Mathf.Clamp01(staminaPoints * damageReductionPerStamina);
            reduction = Mathf.Min(reduction, maxDamageReductionCap);
            return 1f - reduction;
        }

        /// <summary> Плоский бонус к точности по очкам Accuracy. </summary>
        public float GetAccuracyBonus(int accuracyPoints)
            => Mathf.Max(0, accuracyPoints) * accuracyPerPoint;
    }
}
