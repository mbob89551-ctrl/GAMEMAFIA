// Минимальная версия, чтобы проект собрался.
// Потом добавим детали, если нужно.
using System;
using System.Collections.Generic;
using UnityEngine;
using PandaMafia.Data.Shared; // для WeaponCategory

namespace PandaMafia.Data.Skills
{
    [CreateAssetMenu(
        fileName = "WeaponSkillTrack",
        menuName = "PandaMafia/Skills/WeaponSkillTrack")]
    public class WeaponSkillTrack : ScriptableObject
    {
        [Header("К какой категории относится эта дорожка?")]
        public WeaponCategory category = WeaponCategory.Pistols;

        [Serializable]
        public struct LevelBonus
        {
            [Min(1)] public int level;
            [Range(0f,100f)] public float damagePercent;        // +% к урону
            public float accuracyFlat;                          // +точность (абстрактно)
            [Range(0f,100f)] public float recoilReducePercent;  // -% отдачи/разброса
            [Range(0f,100f)] public float reloadTimeReducePercent; // -% времени перезарядки
        }

        public List<LevelBonus> bonuses = new();

        public LevelBonus GetBonusForLevel(int level)
        {
            for (int i = 0; i < bonuses.Count; i++)
                if (bonuses[i].level == level) return bonuses[i];
            return default;
        }
    }
}
