// =======================================================
// EnemyDummy — простой носитель параметров цели для теста боя.
// Держит HP, уровень, стамину и «геометрию» (дистанция/уворот).
// =======================================================
using UnityEngine;

namespace PandaMafia.Runtime.Combat
{
    public class EnemyDummy : MonoBehaviour
    {
        [Header("Боевая модель")]
        [Min(1)]  public int   level           = 1;
        [Min(0)]  public int   stamina         = 0;

        [Header("HP")]
        [Min(1)]  public int   maxHp           = 30;
        [HideInInspector] public int currentHp;

        [Header("Геометрия / уворот")]
        [Tooltip("Расстояние до стрелка (в условных метрах/клетках).")]
        [Min(0f)] public float distance        = 5f;

        [Tooltip("Куда цель смещается (нормализовано).")]
        public Vector2 dodgeDir = new Vector2(-1, 0);

        [Tooltip("Сила уворота 0..1 (0 — нет, 1 — максимум).")]
        [Range(0f,1f)] public float dodgeStrength01 = 0.0f;

        private void Awake()
        {
            currentHp = Mathf.Max(1, maxHp);
        }

        public void ResetHp()
        {
            currentHp = Mathf.Max(1, maxHp);
        }

        public void ApplyDamage(int dmg)
        {
            currentHp = Mathf.Max(0, currentHp - Mathf.Max(0, dmg));
        }

        public bool IsDead => currentHp <= 0;
    }
}
