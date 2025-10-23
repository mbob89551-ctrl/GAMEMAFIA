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
        public Sprite icon; // ← добавили это поле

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

        // -------- Основные боевые параметры --------
        [Header("Основные параметры боя")]
        [Min(0)] public int basePower = 0;               // Для "силы предмета"/рейтинга
        [Min(0)] public int damageMin = 1;               // Урон: от
        [Min(0)] public int damageMax = 1;               // Урон: до
        [Range(0, 100)] public int hitChancePercent = 100; // Шанс попадания, %
        [Min(0)] public int rangeInTurns = 0;            // Дальность в ходах (0 = вплотную)
        [Min(1)] public int shotsPerTurn = 1;            // Выстрелов за ход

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

        // -------- Экипировка / Вес / уровень --------
        [Header("Экипировка / Вес")]
        [Min(0)] public int weight = 0;
        [Min(0)] public int minCombatLevel = 0;

        // -------- Экономика / Склад --------
        [Header("Экономика / Склад")]
        [Min(0)] public long priceGold = 0;
        [Min(0)] public int durability = 0;
        [Min(0)] public int stockCurrent = 0;
        [Min(0)] public int stockMax = 0;

        // -------- Подсказка для UI --------
        public string GetSlotHint()
            => handling == HandlingType.TwoHand ? "Правая+левая рука" : "Правая рука, левая рука";

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (damageMax < damageMin) damageMax = damageMin;
            if (shotsPerTurn < 1) shotsPerTurn = 1;
            if (hitChancePercent < 0) hitChancePercent = 0;
            if (hitChancePercent > 100) hitChancePercent = 100;
            if (stockCurrent > stockMax && stockMax > 0) stockCurrent = stockMax;

            // Если displayName пуст — показываем имя ассета
            displayName = string.IsNullOrWhiteSpace(displayName) ? name : displayName.Trim();
            description = description?.Trim();
        }
#endif
    }
}
