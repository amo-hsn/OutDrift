using System.Collections.Generic;
using UnityEngine;

// =============================================================
// CombatUtil
// PURPOSE: Small shared combat helpers: who is an enemy of whom,
//          area (explosion) damage, and finding the nearest target.
//          Keeping these in one place means every weapon follows the same rules.
// ATTACH TO: nothing. Static helper class called by other scripts.
// =============================================================
public static class CombatUtil
{
    static readonly HashSet<Health> hitThisBlast = new HashSet<Health>();
    static readonly Collider[] overlapBuffer = new Collider[64];

    /// <summary>True if something on team 'attacker' is allowed to hurt something on team 'victim'.</summary>
    public static bool AreEnemies(Team attacker, Team victim)
    {
        if (attacker == victim) return false;
        // Meteors (Neutral) can be shot by anyone, but meteors never "attack".
        if (victim == Team.Neutral) return true;
        if (attacker == Team.Neutral) return false;
        return true; // Player1 vs Player2, players vs Enemy
    }

    /// <summary>Damages every enemy Health inside a sphere once. Used by bombs, mines and missiles.</summary>
    public static void Explode(Vector3 center, float radius, float damage, Team attackerTeam, GameObject source)
    {
        hitThisBlast.Clear();
        int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Health h = overlapBuffer[i].GetComponentInParent<Health>();
            if (h == null || h.IsDead || hitThisBlast.Contains(h)) continue;
            if (!AreEnemies(attackerTeam, h.Team)) continue;
            hitThisBlast.Add(h);
            h.TakeDamage(damage, source, false);
        }
    }

    /// <summary>
    /// Finds the closest living enemy of 'team'. If 'forward' is not zero, only targets
    /// in front of 'from' (within the given cone, in degrees) count.
    /// </summary>
    public static Health FindNearestEnemy(Team team, Vector3 from, float maxDistance, Vector3 forward, float coneAngle = 180f)
    {
        Health best = null;
        float bestDist = maxDistance * maxDistance;
        List<Health> all = Health.All;
        for (int i = 0; i < all.Count; i++)
        {
            Health h = all[i];
            if (h == null || h.IsDead || !h.IsTargetable) continue;
            if (!AreEnemies(team, h.Team) || h.Team == Team.Neutral) continue;

            Vector3 to = h.AimPoint - from;
            float d = to.sqrMagnitude;
            if (d > bestDist) continue;
            if (forward != Vector3.zero && Vector3.Angle(forward, to) > coneAngle) continue;
            best = h;
            bestDist = d;
        }
        return best;
    }

    /// <summary>Works out which team a damage source belongs to (the ship that fired, for example).</summary>
    public static bool TryGetTeam(GameObject source, out Team team)
    {
        team = Team.Neutral;
        if (source == null) return false;
        Health h = source.GetComponentInParent<Health>();
        if (h == null) return false;
        team = h.Team;
        return true;
    }
}
