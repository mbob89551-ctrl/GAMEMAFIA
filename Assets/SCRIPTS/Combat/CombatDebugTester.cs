// =======================================================
// CombatDebugTester — мини-тестер залпа для инспектора.
// Никакого ввода с клавиатуры. Запусти через контекст-меню
// на компоненте: ••• -> Test Burst  (или вызовется в Start)
// =======================================================
using UnityEngine;
using PandaMafia.Data.Shared;   // CombatStats
using PandaMafia.Data.Weapons;  // WeaponData

namespace PandaMafia.Runtime.Combat
{
    public class CombatDebugTester : MonoBehaviour
    {
        [Header("Data")]
        public CombatStats rules;
        public WeaponData  weapon;

        [Header("Shooter / Target")]
        [Min(0)] public int shooterAccuracy = 10;
        [Min(0)] public int targetStamina   = 0;

        [Header("Geometry")]
        [Min(0)] public float distance = 5f;
        public Vector2 aimDir   = Vector2.right;
        public Vector2 dodgeDir = Vector2.left;

        [Header("Debug")]
        public int randomSeed = 12345;

        private System.Random _rng;

        private void Awake()
        {
            _rng = new System.Random(randomSeed);
        }

        private void Start()
        {
            // Один прогон при старте, чтобы увидеть лог
            TestBurst();
        }

        [ContextMenu("Test Burst")]
        public void TestBurst()
        {
            if (rules == null || weapon == null)
            {
                Debug.LogWarning("[CombatDebugTester] Assign Rules (CombatStats) and Weapon.");
                return;
            }

            var res = CombatMath.FireBurst(
                rules,
                weapon,
                shooterAccuracy,
                distance,
                aimDir,
                dodgeDir,
                targetStamina,
                _rng
            );

            Debug.Log($"[Burst] weapon={weapon.displayName}  shots={res.shots}  hits={res.hits}  dmg={res.damageTotal} " +
                      $"(head={res.headHits}, torso={res.torsoHits}, legs={res.legHits})");
        }
    }
}
