// =======================================================
// HeroData — БАЗОВЫЙ ШАБЛОН ГЕРОЯ (ScriptableObject).
// Здесь только стартовые данные (никакой логики):
// - имя/ID
// - стартовые атрибуты
// - стартовый уровень/опыт/поинты
// - стартовые "жизни" и "энергия" (если используем)
// - ссылки на правила/прогрессию (чтобы хранить их рядом)
//
// Потом PlayerData (runtime) будет создавать "живой" экземпляр,
// взяв эти стартовые значения из HeroData.
// =======================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using PandaMafia.Data.Shared;
using PandaMafia.Data.Progression;
using PandaMafia.Data.Skills;

namespace PandaMafia.Data.Heroes
{
    [CreateAssetMenu(
        fileName = "HeroData",
        menuName = "PandaMafia/Heroes/HeroData")]
    public class HeroData : ScriptableObject
    {
        [Header("Идентификация")]
        [Tooltip("Уникальный ключ (для сохранений/аналитики).")]
        public string id;

        [Tooltip("Имя героя для UI.")]
        public string displayName = "Panda";

        [Header("Стартовые атрибуты")]
        [Tooltip("Стартовые очки атрибутов (распределены).")]
        public AttributeSet baseAttributes = new AttributeSet(str:1, hp:6, sta:1, acc:1);

        [Header("Стартовый прогресс героя")]
        [Min(1)] public int startLevel = 0;     // уровень с которого начинаем
        [Min(0)] public long startXp = 0;       // сколько XP уже есть
        [Min(0)] public int unspentAttributePoints = 0; // свободные поинты на старте

        [Header("Ресурсы (жизни/энергия) на старте")]
        [Tooltip("Стартовое количество 'жизней' (обычно = максимум из GameRules).")]
        [Min(0)] public int startLives = 0;

        [Tooltip("Стартовая энергия (если используем энергию для PVE).")]
        [Min(0)] public int startEnergy = 100;

        [Header("Ссылки на правила/таблицы (заполни ассетами)")]
        public LevelProgression levelProgression; // твой LevelProgression.asset
        public CombatStats statRules;               // твой StatRules.asset
        public GameRules gameRules;               // твой GameRules.asset

        [Header("Дорожки навыков владения оружием (опционально)")]
        [Tooltip("Список дорожек навыков по категориям оружия. Можно заполнить позже.")]
        public List<WeaponSkillTrack> weaponSkillTracks = new();

        // --------- Утилита: узнать бонусы по категории навыка (если заполнено) ---------
        public WeaponSkillTrack GetSkillTrackForCategory(Data.Shared.WeaponCategory cat)
        {
            for (int i = 0; i < weaponSkillTracks.Count; i++)
            {
                if (weaponSkillTracks[i] != null && weaponSkillTracks[i].category == cat)
                    return weaponSkillTracks[i];
            }
            return null;
        }
    }
}
