// =======================================================
// WeaponData — паспорт оружия (ScriptableObject).
// Храним ТОЛЬКО данные: название, категории, урон, спрайты и т.д.
// Никакой игровой логики здесь нет.
// =======================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using PandaMafia.Data.Shared; // StatType, WeaponCategory, HandlingType

namespace PandaMafia.Data.Weapons
{
    [CreateAssetMenu(fileName = "WeaponData", menuName = "PandaMafia/Weapons/WeaponData")]
    public class WeaponData : ScriptableObject
    {
        // -------- Идентификатор --------
        [Header("Идентификатор (уникальный)")]
        [Tooltip("Строковый ID для сохранений/поиска (например: pistol_makarov).")]
        public string id;

        // -------- Визуал для UI / Иконки --------
        [Header("Визуал для UI / Иконки")]
        [Tooltip("Иконка оружия для интерфейса (магазин, инвентарь и т.д.)")]
        public Sprite icon;

        // -------- Визуал на герое (paper-doll) --------
        [Header("Визуал на герое (UI, paper-doll)")]
        [Tooltip("Спрайт оружия в ПРАВОЙ руке героя (UI).")]
        public Sprite rightHandSprite;
        [Tooltip("Спрайт оружия в ЛЕВОЙ руке героя (UI).")]
        public Sprite leftHandSprite;

        // -------- Идентификация / Классификация --------
        [Header("Идентификация / Классификация")]
        public string displayName;                        // Имя для UI
        [TextArea(2, 4)] public string description;       // Описание для UI
        public WeaponCategory category;                   // Категория (и навык владения)
        public HandlingType handling = HandlingType.OneHand; // Хват: OneHand/TwoHand

        // -------- БОЙ (новая модель) --------
        [Header("Бой / Точность / Дальность (Новая модель)")]
        [Range(0f, 1f)] public float baseHitChance = 0.40f; // базовый шанс попадания 0..1
        [Min(1)]        public int   shotsPerTurn  = 1;     // выстрелов за ход (очередь)

        [Tooltip("Урон одним патроном (до множителей за части тела).")]
        [Min(0)]        public int   damagePerBullet = 1;

        [Tooltip("Эффективная дальность — до неё без штрафа (в твоих единицах).")]
        [Min(0f)]       public float effectiveRange = 5f;

        [Tooltip("Граница Tier2 (штраф 2 уровня).")]
        [Min(0f)]       public float rangeTier2 = 10f;

        [Tooltip("Граница Tier3+ (сильный штраф).")]
        [Min(0f)]       public float rangeTier3 = 20f;

        [Header("Вес предмета")]
        [Min(0)] public int weight = 1;

        // -------- Требования к использованию --------
        [Header("Требования к использованию (опционально)")]
        [Tooltip("Если пусто — требований нет. Иначе проверяем атрибуты игрока.")]
        public List<Requirement> requirements = new();

        [Serializable]
        public struct Requirement
        {
            public StatType stat;
            [Min(0)] public int value;
        }

        // -------- Экономика / Склад --------
        [Header("Экономика / Склад")]
        [Min(0)] public long priceGold   = 0;
        [Min(0)] public int  durability  = 0;
        [Min(0)] public int  stockCurrent = 0;
        [Min(0)] public int  stockMax     = 0;

        // -------- Подсказка для UI --------
        public string GetSlotHint()
            => handling == HandlingType.TwoHand ? "Правая+левая рука" : "Правая рука, левая рука";

#if UNITY_EDITOR
        private void OnValidate()
        {
            // защита от мусора
            shotsPerTurn = Mathf.Max(1, shotsPerTurn);
            baseHitChance = Mathf.Clamp01(baseHitChance);

            if (stockMax > 0 && stockCurrent > stockMax)
                stockCurrent = stockMax;

            displayName = string.IsNullOrWhiteSpace(displayName) ? name : displayName.Trim();
            description = description?.Trim();

            // гарантируем корректный порядок границ дальности
            if (rangeTier2 < effectiveRange) rangeTier2 = effectiveRange;
            if (rangeTier3 < rangeTier2)     rangeTier3 = rangeTier2;
        }
#endif
    }
}
