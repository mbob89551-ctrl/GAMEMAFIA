// =======================================================
// AttributeSet — удобная "коробочка" для наших 4 атрибутов.
// Используем в HeroData и позже в PlayerData.
// =======================================================
using System;
using UnityEngine;

namespace PandaMafia.Data.Shared
{
    [Serializable]
    public struct AttributeSet
    {
        [Min(0)] public int Strength; // переносимый вес
        [Min(0)] public int Health;   // +HP по правилам StatRules
        [Min(0)] public int Stamina;  // редукция урона
        [Min(0)] public int Accuracy; // точность

        public AttributeSet(int str, int hp, int sta, int acc)
        {
            Strength = str; Health = hp; Stamina = sta; Accuracy = acc;
        }
    }
}
