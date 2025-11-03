// =======================================================
// CombatDebugTester — мини-тестер залпа из CombatMath.
// В инспекторе задай: Rules (CombatStats) и Weapon (WeaponData).
// Нажми Play → в контекст-меню компонента выбери Fire Test Burst.
// Скрипт сам отлавливает частые ошибки и пишет понятные логи.
// =======================================================
using UnityEngine;
using PandaMafia.Data.Weapons;
using PandaMafia.Runtime.Combat;   // BodyPart, CombatMath
using PandaMafia.Data.Shared;      // CombatStats

[DisallowMultipleComponent]
public class CombatDebugTester : MonoBehaviour
{
    [Header("Data")]
    public CombatStats rules;      // <- перетащи CombatStats.asset
    public WeaponData  weapon;     // <- перетащи любой WeaponData (например, пистолет)

    [Header("Shooter / Target")]
    [Min(0)] public int shooterAccuracy = 10;
    [Min(0)] public int targetStamina   = 0;

    [Header("Geometry")]
    [Min(0)] public float distance = 5f;
    public Vector2 aimDir   = new Vector2(1, 0);
    public Vector2 dodgeDir = new Vector2(-1, 0);
    [Range(0f,1f)] public float dodgeStrength01 = 0f;

    [Header("Debug")]
    public int randomSeed = 12345;

    // Быстрый самотест на корректность ссылок/данных
    bool Validate(out string reason)
    {
        if (rules == null) { reason = "Rules (CombatStats) не задан."; return false; }
        if (weapon == null) { reason = "Weapon (WeaponData) не задан."; return false; }

        if (weapon.shotsPerTurn <= 0) { reason = $"У '{weapon.name}' shotsPerTurn <= 0"; return false; }
        if (weapon.baseHitChance < 0f || weapon.baseHitChance > 1f)
        {
            reason = $"У '{weapon.name}' baseHitChance вне 0..1";
            return false;
        }
        reason = null;
        return true;
    }

    [ContextMenu("Fire Test Burst")]
    void FireTestBurst()
    {
        if (!Validate(out var why))
        {
            Debug.LogError($"[CombatDebugTester] Нельзя выполнить тест: {why}", this);
            return;
        }

        var rng = new System.Random(System.Environment.TickCount);


        var result = CombatMath.RollBurst(
            weapon,
            rules,
            shooterAccuracy,
            targetStamina,
            distance,
            aimDir,
            dodgeDir,
            dodgeStrength01,
            rng
        );

        Debug.Log(
            $"[Burst] weapon={weapon.name}  shots={result.shots}  hits={result.hits}  " +
            $"dmg={result.totalDamage}  (head={result.headHits}, torso={result.torsoHits}, legs={result.legsHits})",
            this
        );
    }
}
