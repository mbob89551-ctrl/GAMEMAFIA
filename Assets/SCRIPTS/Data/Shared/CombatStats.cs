// =======================================================
// CombatStats — числа-баланс, крутилки из инспектора.
// Никакой игровой логики, только параметры + удобные геттеры.
// =======================================================
using UnityEngine;

namespace PandaMafia.Data.Shared
{
    [CreateAssetMenu(fileName = "CombatStats", menuName = "PandaMafia/Rules/Combat Stats")]
    public class CombatStats : ScriptableObject
    {
        [Header("— Strength → Carry Weight —")]
        [Tooltip("1 очко Strength = столько же веса переноски.")]
        public float carryPerStrength = 1f;
        public float GetMaxCarryWeight(int strength) => Mathf.Max(0f, strength * carryPerStrength);

        // --------------------------------------------------

        [Header("— Accuracy → логистический прирост —")]
        [Tooltip("Сколько добавляется к логиту за 1 Accuracy (≈ наклон кривой).")]
        public float accuracyLogitPerPoint = 0.045f;

        // =======================================================
        // --- Accuracy → бонус к точности (старый метод, восстановлен для совместимости)
        // =======================================================
        public float GetAccuracyBonus(int accuracy)
        {
            // Используем логистическую кривую, чтобы рост был плавный и ограниченный.
            // При 0 → бонус ≈ 0; при 20+ → бонус постепенно стремится к 1.0 (100%)
            float logit = accuracy * accuracyLogitPerPoint;
            float bonus = Sigmoid(logit);

            // нормализуем бонус: от 0 до 1
            bonus = Mathf.Clamp01(bonus);
            return bonus;
        }

[Header("— Части тела / множители урона —")]
[Tooltip("Множитель урона при попадании в голову")]
public float bodyMulHead  = 2.0f;
[Tooltip("Множитель урона при попадании в торс")]
public float bodyMulTorso = 1.0f;
[Tooltip("Множитель урона при попадании в ноги")]
public float bodyMulLegs  = 0.75f;

// Базовые веса распределения (до нормализации)
[Header("— Части тела / базовые веса (0..1, будут нормализованы) —")]
public float bodyWHeadBase  = 0.12f;
public float bodyWTorsoBase = 0.58f;
public float bodyWLegsBase  = 0.30f;

// Насколько «разброс» (stray) смещает вероятность с торса к ногам (0..1)
[Range(0f, 1f)]
public float bodyStrayToLegs = 0.50f;



        [Tooltip("Жёсткий верхний зажим итогового шанса.")]
        public float hitChanceMax = 0.95f;

        [Header("— Микрошанс (stray floor) —")]
        [Tooltip("Минимальный страховочный шанс попадания.")]
        public float strayFloorBase = 0.03f;
        [Tooltip("Добавка к страховочному шансу за 1 Accuracy.")]
        public float strayFloorPerAcc = 0.002f;
        [Tooltip("Добавка к страховочному шансу за одну ступень дальности.")]
        public float strayFloorPerDistTier = 0.02f;
        [Tooltip("Максимум страховочного шанса.")]
        public float strayFloorMax = 0.10f;

        [Header("— Направление (стрельба vs уворот) —")]
        [Tooltip("Максимальный штраф, если цель уходит 'от пуль'.")]
        public float dodgeMax = 0.40f;
        [Tooltip("Максимальный бонус, если цель 'вбегает' в очередь.")]
        public float aimAssistMax = 0.10f;

        [Header("— Дальность: множители точности —")]
        [Tooltip("Множитель точности на средней дистанции (Tier2).")]
        public float rangeMulTier2 = 0.85f;
        [Tooltip("Множитель точности на дальней дистанции (Tier3+).")]
        public float rangeMulTier3 = 0.70f;

        // --------------------------------------------------

        [Header("— Stamina → снижение входящего урона —")]
        [Tooltip("c в формуле (1 / (1 + c*Stamina))^alpha")]
        public float staminaC = 0.03f;
        [Tooltip("alpha в формуле (1 / (1 + c*Stamina))^alpha")]
        public float staminaAlpha = 0.85f;

        public float GetIncomingDamageMultiplier(int stamina)
        {
            float m = 1f / (1f + staminaC * Mathf.Max(0, stamina));
            m = Mathf.Pow(m, staminaAlpha);
            return Mathf.Clamp(m, 0.1f, 1f);
        }

        // --------------------------------------------------

        [Header("— HP —")]
        [Tooltip("Сколько HP даёт 1 очко атрибута Health.")]
        public int hpPerHealthPoint = 6;
        public int GetMaxHp(int health) => Mathf.Max(0, health * hpPerHealthPoint);

        // --------------------------------------------------
        // Вспомогательные функции для логистики:
        public static float Sigmoid(float x) => 1f / (1f + Mathf.Exp(-x));
        public static float Logit(float p)
        {
            p = Mathf.Clamp(p, 0.0001f, 0.9999f);
            return Mathf.Log(p / (1f - p));
        }
    }
}
