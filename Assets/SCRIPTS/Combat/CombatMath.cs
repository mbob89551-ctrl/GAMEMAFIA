// =======================================================
// CombatMath — математика попаданий/очередей/частей тела.
// Учитывает Accuracy, направление уворота, дальность и
// «страховочный пол» на дальних дистанциях.
// Части тела: Head / Torso / Legs
// =======================================================
using UnityEngine;
using PandaMafia.Data.Shared;   // CombatStats
using PandaMafia.Data.Weapons;  // WeaponData

namespace PandaMafia.Runtime.Combat
{
    public enum BodyPart { Head, Torso, Legs }

    public struct HitEvent
    {
        public bool hit;
        public BodyPart part;
        public int damage;
    }

    public struct BurstResult
    {
        public int shots;        // выстрелов в залпе
        public int hits;         // успешных попаданий
        public int damageTotal;  // суммарный урон
        public int headHits, torsoHits, legHits;

        // ---------- Back-compat алиасы для старых тестов ----------
        // Некоторые старые скрипты ожидают эти имена:
        public int totalDamage => damageTotal; // alias
        public int legsHits    => legHits;     // alias
        // (при необходимости можно добавить и другие алиасы)
    }

    public static class CombatMath
    {
        // ---------- Дистанция → Tier ----------
        // 0: <= effectiveRange
        // 1: (effectiveRange, rangeTier2]
        // 2: (rangeTier2, rangeTier3]
        // 3+: > rangeTier3
        public static int GetDistanceTier(float distance, WeaponData w)
        {
            if (distance <= w.effectiveRange) return 0;
            if (distance <= w.rangeTier2)     return 1;
            if (distance <= w.rangeTier3)     return 2;
            return 3;
        }

        // ---------- Мультипликатор дистанции на шанс ----------
        public static float GetRangeMul(int tier, CombatStats s)
        {
            if (tier <= 0) return 1f;
            if (tier == 1) return Mathf.Clamp01(s.rangeMulTier2);
            return Mathf.Clamp01(s.rangeMulTier3); // tier >= 2
        }

        // ---------- «Страховочный пол» (микрошанс на попадание) ----------
        public static float GetStrayFloor(int accuracy, int distTier, CombatStats s)
        {
            float p = s.strayFloorBase
                    + s.strayFloorPerAcc * Mathf.Max(0, accuracy)
                    + s.strayFloorPerDistTier * Mathf.Max(0, distTier);
            return Mathf.Clamp(p, 0f, s.strayFloorMax);
        }

        // ---------- Модификатор направления (стрельба vs уворот) ----------
        public static float GetDirectionMul(Vector2 aimDir, Vector2 dodgeDir, CombatStats s)
        {
            if (aimDir.sqrMagnitude <= 0.0001f || dodgeDir.sqrMagnitude <= 0.0001f)
                return 1f;

            float align = Vector2.Dot(aimDir.normalized, dodgeDir.normalized); // [-1..+1]
            float t = (align + 1f) * 0.5f; // [0..1]
            float minMul = 1f - Mathf.Clamp01(s.dodgeMax);
            float maxMul = 1f + Mathf.Clamp01(s.aimAssistMax);
            return Mathf.Lerp(maxMul, minMul, t); // при -1 -> minMul; при +1 -> maxMul
        }

        // ---------- Итоговый шанс попадания одним патроном ----------
        public static float ComputeHitChance(
            WeaponData w,
            CombatStats s,
            int shooterAccuracy,
            float distance,
            Vector2 aimDir,
            Vector2 dodgeDir)
        {
            // 1) логистический ап от Accuracy вокруг точки 10
            float baseP = Mathf.Clamp01(w.baseHitChance);
            float logit = CombatStats.Logit(baseP);
            logit += s.accuracyLogitPerPoint * (shooterAccuracy - 10);
            float pAcc = CombatStats.Sigmoid(logit);

            // 2) дистанция
            int tier   = GetDistanceTier(distance, w);
            float mR   = GetRangeMul(tier, s);

            // 3) направление
            float mDir = GetDirectionMul(aimDir, dodgeDir, s);

            // 4) склейка + клампы с учётом «пола»
            float p = pAcc * mR * mDir;
            float floor = GetStrayFloor(shooterAccuracy, tier, s);
            return Mathf.Clamp(p, floor, s.hitChanceMax);
        }

        // ---------- Выбор части тела ----------
        public static BodyPart RollBodyPart(CombatStats s, float stray01, System.Random rng)
        {
            float wHead  = Mathf.Max(0.0001f, s.bodyWHeadBase);
            float wTorso = Mathf.Max(0.0001f, s.bodyWTorsoBase);
            float wLegs  = Mathf.Max(0.0001f, s.bodyWLegsBase);

            float shift = s.bodyStrayToLegs * Mathf.Clamp01(stray01);
            float move  = wTorso * shift;
            wTorso -= move;
            wLegs  += move;

            float sum = wHead + wTorso + wLegs;
            wHead  /= sum; wTorso /= sum; wLegs /= sum;

            float r = (float)rng.NextDouble();
            if (r < wHead) return BodyPart.Head;
            r -= wHead;
            if (r < wTorso) return BodyPart.Torso;
            return BodyPart.Legs;
        }

        public static int ApplyBodyMultiplier(CombatStats s, BodyPart part, int dmgPerBullet)
        {
            switch (part)
            {
                case BodyPart.Head:  return Mathf.RoundToInt(dmgPerBullet * s.bodyMulHead);
                case BodyPart.Legs:  return Mathf.RoundToInt(dmgPerBullet * s.bodyMulLegs);
                default:             return Mathf.RoundToInt(dmgPerBullet * s.bodyMulTorso);
            }
        }

        // ---------- Прокрутка очереди (без брони; с учётом Stamina цели) ----------
        public static BurstResult FireBurst(
            CombatStats s,
            WeaponData w,
            int shooterAccuracy,
            float distance,
            Vector2 aimDir,
            Vector2 dodgeDir,
            int targetStamina = 0,
            System.Random rng = null)
        {
            rng ??= new System.Random();

            var res = new BurstResult { shots = Mathf.Max(1, w.shotsPerTurn) };

            // шанс попадания и «страховочный» пол
            float pHit = ComputeHitChance(w, s, shooterAccuracy, distance, aimDir, dodgeDir);
            int tier = GetDistanceTier(distance, w);
            float stray = GetStrayFloor(shooterAccuracy, tier, s);

            for (int i = 0; i < res.shots; i++)
            {
                bool hit = rng.NextDouble() < pHit;

                // промах может стать «скользящим» попаданием по ногам с шансом stray
                bool fromStray = false;
                if (!hit && rng.NextDouble() < stray)
                {
                    hit = true;
                    fromStray = true;
                }
                if (!hit) continue;

                // выбор части тела
                var part = RollBodyPart(s, stray, rng);
                if (fromStray) part = BodyPart.Legs; // промах → чаще ноги

                // урон одной пулей
                int dmg = ApplyBodyMultiplier(s, part, Mathf.Max(0, w.damagePerBullet));

                // снижение урона от Stamina цели
                float mIn = s.GetIncomingDamageMultiplier(Mathf.Max(0, targetStamina));
                dmg = Mathf.Max(0, Mathf.RoundToInt(dmg * mIn));

                // учёт статистики
                res.hits++;
                res.damageTotal += dmg;
                if (part == BodyPart.Head)      res.headHits++;
                else if (part == BodyPart.Torso) res.torsoHits++;
                else                              res.legHits++;
            }

            return res;
        }

        // ---------- Back-compat: старые вызовы RollBurst() ----------
        // Переадресация на FireBurst(), чтобы старые тесты и дебаг-скрипты не ломались.
        // Параметр dodgeStrength01 сохранён для совместимости, но не используется.
        public static BurstResult RollBurst(
            WeaponData w,
            CombatStats rules,
            int shooterAccuracy,
            int targetStamina,
            float distance,
            Vector2 aimDir,
            Vector2 dodgeDir,
            float dodgeStrength01,
            System.Random rng = null)
        {
            return FireBurst(rules, w, shooterAccuracy, distance, aimDir, dodgeDir, targetStamina, rng);
        }
    }
}
