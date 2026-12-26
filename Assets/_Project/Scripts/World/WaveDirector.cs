using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =============================================================
// WaveDirector
// PURPOSE: Runs the Endless Run like a classic vertical shooter, in a fixed
//          rhythm instead of random clutter:
//            enemy WAVE  ->  short breather  ->  designed OBSTACLE LAYOUT  ->  next wave
//          Every 5th wave is the boss.
//          Waves 1 to 9 are hand-written and arrive in stages (drone Vs and
//          lines, fighters, kamikazes, gunships ...). Fighters, Gunships and
//          2-3 drones of every drone group stay and fight until destroyed;
//          a wave ends only when all its enemies are gone. After wave 10 the
//          list repeats with more enemies per group and +35% health per cycle.
//          Obstacle layouts are planned set pieces built from war ruins:
//          Cruiser Crossing, Gate Run, Minefield, Wall Breach, Debris Belt,
//          Meteor Shower and Crystal Canyon. Crystals are collected in safe,
//          open space: short trails and clusters are scattered through the lane
//          (never inside a layout and never near an obstacle, meteor or enemy).
//          Power-ups and repair kits also float in safe open space every
//          9-15 s, so they can be grabbed without killing anything, and a
//          health kit (+35) appears every 12-18 s while the player is hurt.
//          Meanwhile meteors drift through the lane and crystal rocks float
//          past outside it as scenery.
// ATTACH TO: Managers > Wave Director (EndlessRun).
// SLOTS: the Player and every enemy, obstacle, meteor, pickup and scenery prefab.
// =============================================================
public class WaveDirector : MonoBehaviour
{
    /// <summary>The set piece being flown through right now (0 Cruiser Crossing ... 6 Crystal Canyon), or -1.
    /// SpaceDust reads it to thicken the dust in the debris and ruin zones.</summary>
    public static int CurrentLayout { get; private set; } = -1;

    [Header("Player")]
    [SerializeField] private EndlessShipController player;

    [Header("Enemies")]
    [SerializeField] private GameObject dronePrefab;
    [SerializeField] private GameObject fighterPrefab;
    [SerializeField] private GameObject kamikazePrefab;
    [SerializeField] private GameObject gunshipPrefab;
    [SerializeField] private GameObject bossPrefab;

    [Header("Obstacles (war ruins)")]
    [SerializeField] private GameObject wreckedCruiserPrefab;
    [SerializeField] private GameObject brokenGatePrefab;
    [SerializeField] private GameObject oldMinePrefab;
    [SerializeField] private GameObject defenseWallPrefab;
    [SerializeField] private GameObject debrisFieldPrefab;

    [Header("Meteors")]
    [SerializeField] private GameObject meteorSmallPrefab;
    [SerializeField] private GameObject meteorMediumPrefab;
    [SerializeField] private GameObject meteorLargePrefab;
    [Tooltip("Seconds between drifting meteors (random between x and y).")]
    [SerializeField] private Vector2 meteorInterval = new Vector2(2.5f, 4.5f);

    [Header("Pickups")]
    [SerializeField] private GameObject crystalPrefab;
    [SerializeField] private GameObject crystalClusterPrefab;
    [Tooltip("Power-ups given as the boss reward.")]
    [SerializeField] private GameObject[] rewardPowerUps = new GameObject[0];

    [Header("Scattered crystals (open, safe space)")]
    [Tooltip("Seconds between crystal trails (random between x and y).")]
    [SerializeField] private Vector2 crystalInterval = new Vector2(2.5f, 4f);
    [SerializeField, Range(0f, 1f)] private float clusterChance = 0.15f;
    [Tooltip("Crystals are only placed where nothing harmful is within this distance.")]
    [SerializeField] private float safeRadius = 7f;

    [Header("Scattered power-ups (free to grab)")]
    [Tooltip("Power-ups and repair kits that float in open, safe space, so the player can grab them without killing enemies.")]
    [SerializeField] private GameObject[] scatteredPickups = new GameObject[0];
    [Tooltip("Seconds between scattered power-ups (random between x and y).")]
    [SerializeField] private Vector2 pickupInterval = new Vector2(9f, 15f);

    [Header("Health kits")]
    [Tooltip("A health kit (Repair Kit prefab) floats in safe space this often while the player is hurt (random between x and y).")]
    [SerializeField] private GameObject healthKitPrefab;
    [SerializeField] private Vector2 healthKitInterval = new Vector2(12f, 18f);

    [Header("Scenery (outside the flight box)")]
    [SerializeField] private GameObject crystalRockPrefab;
    [SerializeField] private GameObject[] spaceRockPrefabs = new GameObject[0];
    [SerializeField] private float sceneryInterval = 2.4f;

    [Header("Pacing")]
    [SerializeField] private float spawnZ = 260f;
    [SerializeField] private float breather = 1.5f;
    [Tooltip("Safety net: a wave ends after this many seconds even if enemies are left (they keep fighting).")]
    [SerializeField] private float waveTimeout = 150f;
    [Tooltip("At most this many enemies fight the player at once; later groups wait for room.")]
    [SerializeField, Min(1)] private int maxEngaged = 7;
    [SerializeField, Min(2)] private int bossEvery = 5;
    [SerializeField] private float healthGrowthPerCycle = 0.35f;
    [SerializeField, Min(0)] private int bossCrystals = 20;

    public event Action<int, bool> WaveStarted;          // (wave number, is it a boss wave)
    public event Action<BossController> BossSpawned;
    public event Action<BossController> BossDefeated;

    public int Wave { get; private set; }
    public BossController CurrentBoss { get; private set; }
    public bool Running { get; private set; }
    /// <summary>True while an obstacle layout is passing (no loose crystals are scattered then).</summary>
    public bool InLayout { get; private set; }

    private readonly List<GameObject> live = new List<GameObject>();
    private readonly List<int> layoutOrder = new List<int>();
    private int layoutCursor;
    private int bossCount;
    private bool bossDone;
    private float nextMeteor, nextScenery, nextSmallRock, nextCrystals, nextPickup, nextHealthKit;
    private int hazardMask;

    private Vector2 Box => player != null ? player.BoxHalfSize : new Vector2(12f, 7f);
    private float BoxY => player != null ? player.BoxCenterY : 0f;
    private static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);

    void Start()
    {
        hazardMask = LayerMask.GetMask("Obstacle", "Rock", "Enemy");
        // Scenery is there from the first frame, so the start never looks empty.
        for (float z = 40f; z < spawnZ; z += 55f) SpawnScenery(z);
    }

    /// <summary>Called by the GameManager when the countdown ends.</summary>
    public void Begin()
    {
        if (Running) return;
        Running = true;
        nextMeteor = Time.time + 3f;
        nextCrystals = Time.time + 1f;
        nextPickup = Time.time + Rand(5f, 8f);
        nextHealthKit = Time.time + Rand(8f, 12f);
        StartCoroutine(RunLoop());
    }

    public void Stop()
    {
        Running = false;
        StopAllCoroutines();
    }

    void Update()
    {
        if (GameManager.WorldSpeed <= 0.01f) return;
        if (Time.time >= nextScenery)
        {
            nextScenery = Time.time + sceneryInterval * Rand(0.7f, 1.3f);
            SpawnScenery(spawnZ + 40f);
        }
        if (Time.time >= nextSmallRock && spaceRockPrefabs.Length > 0)
        {
            nextSmallRock = Time.time + Rand(0.3f, 0.7f);
            GameObject p = spaceRockPrefabs[UnityEngine.Random.Range(0, spaceRockPrefabs.Length)];
            Vector3 pos = OutsideBox(18f, 45f, spawnZ * Rand(0.4f, 1f));
            GameObject go = ObjectPool.Get(p, pos, UnityEngine.Random.rotation);
            if (go != null) go.transform.localScale = Vector3.one * Rand(0.25f, 0.8f);
        }
        if (Running && !InLayout && Time.time >= nextCrystals)
        {
            nextCrystals = Time.time + Rand(crystalInterval.x, crystalInterval.y);
            ScatterCrystals();
        }
        if (Running && !InLayout && Time.time >= nextHealthKit)
        {
            nextHealthKit = Time.time + Rand(healthKitInterval.x, healthKitInterval.y);
            Health ph = player != null ? player.GetComponent<Health>() : null;
            if (healthKitPrefab != null && ph != null && ph.Fraction < 0.999f) PlaceSafely(healthKitPrefab, false);
        }
        if (Running && !InLayout && Time.time >= nextPickup)
        {
            nextPickup = Time.time + Rand(pickupInterval.x, pickupInterval.y);
            ScatterPickup();
        }
        if (Running && Time.time >= nextMeteor)
        {
            nextMeteor = Time.time + Rand(meteorInterval.x, meteorInterval.y);
            SpawnMeteor(new Vector3(Rand(-Box.x - 4f, Box.x + 4f), BoxY + Rand(-Box.y - 2f, Box.y + 2f), spawnZ), 1.5f);
        }
    }

    // ------------------------------------------------------------ main loop
    IEnumerator RunLoop()
    {
        while (Running)
        {
            Wave++;
            bool boss = Wave % bossEvery == 0;
            WaveStarted?.Invoke(Wave, boss);
            yield return new WaitForSeconds(1.2f);   // let the "WAVE n" banner read

            if (boss) yield return BossRoutine();
            else yield return EnemyWave(Wave);

            yield return new WaitForSeconds(breather);
            yield return Layout();
        }
    }

    // ------------------------------------------------------------ enemy waves
    // Each wave arrives in stages. Fighters and Gunships always stay and fight until destroyed; most
    // drones sweep through in formation (firing once), but 2 or 3 of each drone group stay as well.
    // The next stage waits until there is room (at most maxEngaged fighting at once), and the wave
    // only ends when every enemy is gone, so nothing just flies off screen.
    IEnumerator EnemyWave(int n)
    {
        live.Clear();
        int k = (n - 1) % (bossEvery * 2) + 1;                 // 1..10 (5 and 10 are bosses)
        int cycle = (n - 1) / (bossEvery * 2);                 // 0 for waves 1-9, 1 for 11-19 ...
        float scale = 1f + cycle * healthGrowthPerCycle;
        int more = cycle;                                      // every cycle adds enemies to each group
        float cy = BoxY;

        switch (k)
        {
            case 1:
                Formation(dronePrefab, "V", 5 + more, new Vector2(0f, cy + 1f), scale, 2);
                yield return Stage(4f);
                Formation(dronePrefab, "Line", 5 + more, new Vector2(0f, cy - 2f), scale, 1);
                break;
            case 2:
                Formation(dronePrefab, "Line", 6 + more, new Vector2(0f, cy + 3.5f), scale, 2);
                yield return Stage(1.8f);
                Formation(dronePrefab, "Line", 6 + more, new Vector2(0f, cy - 3.5f), scale, 1);
                yield return Stage(5f);
                Formation(fighterPrefab, "Pair", 2, new Vector2(0f, cy + 2f), scale);
                break;
            case 3:
                Formation(dronePrefab, "V", 7 + more, new Vector2(Rand(-4f, 4f), cy), scale, 2);
                yield return Stage(2f);
                Formation(fighterPrefab, "Line", 3 + more, new Vector2(0f, cy + 2f), scale);
                yield return Stage(6f);
                Formation(dronePrefab, "V", 5 + more, new Vector2(0f, cy - 2f), scale, 2);
                break;
            case 4:
                Formation(kamikazePrefab, "Line", 3 + more, new Vector2(0f, cy), scale);
                yield return Stage(2f);
                Formation(dronePrefab, "Line", 7 + more, new Vector2(0f, cy + Rand(-3f, 3f)), scale, 2);
                yield return Stage(4f);
                Formation(fighterPrefab, "Pair", 2, new Vector2(0f, cy - 2f), scale);
                yield return Stage(3f);
                Formation(kamikazePrefab, "Pair", 2, new Vector2(0f, cy + 2f), scale);
                break;
            case 6:
                Formation(gunshipPrefab, "Single", 1, new Vector2(0f, cy + 3f), scale);
                yield return Stage(2.5f);
                Formation(dronePrefab, "V", 7 + more, new Vector2(0f, cy - 2f), scale, 2);
                yield return Stage(5f);
                Formation(fighterPrefab, "Pair", 2 + more, new Vector2(0f, cy + 2f), scale);
                break;
            case 7:
                Formation(fighterPrefab, "Line", 4 + more, new Vector2(0f, cy + 2f), scale);
                yield return Stage(3f);
                Formation(kamikazePrefab, "Line", 3, new Vector2(Rand(-6f, 6f), cy), scale);
                yield return Stage(4f);
                Formation(dronePrefab, "V", 6 + more, new Vector2(0f, cy - 1f), scale, 2);
                break;
            case 8:
                Formation(dronePrefab, "V", 6 + more, new Vector2(-6f, cy + 2f), scale, 1);
                yield return Stage(1f);
                Formation(dronePrefab, "V", 6 + more, new Vector2(6f, cy - 2f), scale, 1);
                yield return Stage(1.2f);
                Formation(dronePrefab, "V", 6 + more, new Vector2(0f, cy), scale, 1);
                yield return Stage(5f);
                Formation(fighterPrefab, "Line", 3 + more, new Vector2(0f, cy + 3f), scale);
                break;
            default:   // 9
                Formation(gunshipPrefab, "Pair", 2, new Vector2(0f, cy + 3f), scale);
                yield return Stage(3f);
                Formation(fighterPrefab, "Line", 3 + more, new Vector2(0f, cy - 2f), scale);
                yield return Stage(4f);
                Formation(kamikazePrefab, "Pair", 2, new Vector2(0f, cy), scale);
                yield return Stage(3f);
                Formation(dronePrefab, "V", 7 + more, new Vector2(0f, cy + 1f), scale, 3);
                break;
        }

        // The wave is over only when every enemy is destroyed (sweeping drones that fly past count as gone).
        float giveUp = Time.time + waveTimeout;
        while (Time.time < giveUp && AliveCount() > 0) yield return null;
    }

    /// <summary>Waits a little before the next group, and longer if too many enemies are already fighting.</summary>
    IEnumerator Stage(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        float giveUp = Time.time + 20f;
        while (EngagedCount() >= maxEngaged && Time.time < giveUp) yield return null;
    }

    int AliveCount()
    {
        int n = 0;
        foreach (GameObject go in live) if (go != null && go.activeInHierarchy) n++;
        return n;
    }

    int EngagedCount()
    {
        int n = 0;
        foreach (GameObject go in live)
        {
            if (go == null || !go.activeInHierarchy) continue;
            EnemyAI ai = go.GetComponent<EnemyAI>();
            if (ai != null && ai.Stays) n++;
        }
        return n;
    }

    /// <summary>Spawns a formation. "stayers" drones of it (picked at random) stay and fight.</summary>
    void Formation(GameObject prefab, string shape, int count, Vector2 centre, float healthScale, int stayers = 0)
    {
        if (prefab == null) return;
        float seed = Rand(0f, 10f);
        var picks = new List<int>();
        for (int i = 0; i < count; i++) picks.Insert(UnityEngine.Random.Range(0, picks.Count + 1), i);
        picks.RemoveRange(Mathf.Min(stayers, count), count - Mathf.Min(stayers, count));
        for (int i = 0; i < count; i++)
        {
            float side = i - (count - 1) * 0.5f;
            Vector3 pos = new Vector3(centre.x, centre.y, spawnZ);
            switch (shape)
            {
                case "V": pos.x += side * 4f; pos.z += Mathf.Abs(side) * 7f; pos.y += Mathf.Abs(side) * 0.8f; break;
                case "Line": pos.x += side * 4.2f; break;
                case "Pair": pos.x = (i % 2 == 0 ? -1f : 1f) * 8f; pos.z += i * 6f; break;
                case "Column": pos.z += i * 9f; break;
            }
            pos.x = Mathf.Clamp(pos.x, -Box.x, Box.x);
            pos.y = Mathf.Clamp(pos.y, BoxY - Box.y, BoxY + Box.y);
            GameObject go = ObjectPool.Get(prefab, pos, Quaternion.Euler(0f, 180f, 0f));
            if (go == null) continue;
            Health h = go.GetComponent<Health>();
            if (h != null && h.BaseMax > 1f) h.SetMaxHealth(Mathf.Round(h.BaseMax * healthScale));
            EnemyAI ai = go.GetComponent<EnemyAI>();
            if (ai != null)
            {
                ai.SetGroupSeed(seed);
                ai.SetStays(picks.Contains(i));
            }
            live.Add(go);
        }
    }

    // ------------------------------------------------------------ boss
    IEnumerator BossRoutine()
    {
        if (bossPrefab == null) yield break;
        bossCount++;
        GameObject go = ObjectPool.Get(bossPrefab, new Vector3(0f, BoxY, spawnZ), Quaternion.Euler(0f, 180f, 0f));
        CurrentBoss = go != null ? go.GetComponent<BossController>() : null;
        if (CurrentBoss == null) yield break;
        bossDone = false;
        CurrentBoss.Defeated += OnBossDefeated;
        CurrentBoss.Begin(bossCount);
        BossSpawned?.Invoke(CurrentBoss);
        while (!bossDone) yield return null;
        yield return new WaitForSeconds(3f);
    }

    void OnBossDefeated(BossController boss)
    {
        boss.Defeated -= OnBossDefeated;
        bossDone = true;
        Vector3 at = new Vector3(0f, BoxY, Mathf.Clamp(boss.transform.position.z, 60f, 120f));
        for (int i = 0; i < bossCrystals; i++)
            ObjectPool.Get(crystalPrefab, at + new Vector3(Rand(-7f, 7f), Rand(-4f, 4f), Rand(0f, 25f)), Quaternion.identity);
        if (crystalClusterPrefab != null) ObjectPool.Get(crystalClusterPrefab, at + Vector3.up * 2f, Quaternion.identity);
        for (int i = 0; i < 2 && rewardPowerUps.Length > 0; i++)
        {
            GameObject p = rewardPowerUps[UnityEngine.Random.Range(0, rewardPowerUps.Length)];
            ObjectPool.Get(p, at + new Vector3(i == 0 ? -4f : 4f, -1f, 10f), Quaternion.identity);
        }
        BossDefeated?.Invoke(boss);
        CurrentBoss = null;
    }

    // ------------------------------------------------------------ obstacle layouts
    IEnumerator Layout()
    {
        if (layoutCursor >= layoutOrder.Count)
        {
            // A shuffled order, so every layout is seen before any repeats.
            layoutOrder.Clear();
            for (int i = 0; i < 7; i++) layoutOrder.Insert(UnityEngine.Random.Range(0, layoutOrder.Count + 1), i);
            layoutCursor = 0;
        }
        InLayout = true;
        float length = BuildLayout(layoutOrder[layoutCursor++]);

        // Wait until the layout has travelled past the player.
        float travelled = 0f;
        float need = spawnZ * 0.6f + length;
        while (travelled < need)
        {
            travelled += GameManager.WorldSpeed * Time.deltaTime;
            yield return null;
        }
        InLayout = false;
        CurrentLayout = -1;
    }

    float BuildLayout(int id)
    {
        CurrentLayout = id;
        float z = spawnZ, cy = BoxY;
        switch (id)
        {
            case 0: // Cruiser Crossing: fly over, under, or through the torn gap in the middle.
            {
                float y = cy + Rand(-1.5f, 1.5f);
                Put(wreckedCruiserPrefab, new Vector3(0f, y, z), Vector3.zero, 1f);
                SpawnMeteor(new Vector3(-9f, cy + 5f, z + 40f), 0.5f, meteorMediumPrefab);
                SpawnMeteor(new Vector3(9f, cy - 5f, z + 55f), 0.5f, meteorMediumPrefab);
                return 80f;
            }
            case 1: // Gate Run: three broken gates, each a little off-centre.
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 c = new Vector3(Rand(-4f, 4f), cy + Rand(-2f, 2f), z + i * 45f);
                    Put(brokenGatePrefab, c, new Vector3(0f, 0f, Rand(0f, 360f)), 0.8f);
                }
                return 130f;
            }
            case 2: // Minefield: staggered rows of old mines with a weaving crystal path.
            {
                for (int row = 0; row < 4; row++)
                {
                    float offset = row % 2 == 0 ? 0f : 4f;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -12f + offset + i * 8f;
                        if (x > Box.x) continue;
                        Put(oldMinePrefab, new Vector3(x, cy + Rand(-Box.y * 0.8f, Box.y * 0.8f), z + row * 22f), Vector3.zero, 1f);
                    }
                }
                return 90f;
            }
            case 3: // Wall Breach: an old defence wall; the gap is guarded by switching lasers.
            {
                float y = cy + Rand(-1f, 1f);
                Put(defenseWallPrefab, new Vector3(0f, y, z), Vector3.zero, 1f);
                return 60f;
            }
            case 4: // Debris Belt: girders and plates from the war, plus a few meteors.
            {
                Put(debrisFieldPrefab, new Vector3(Rand(-3f, 3f), cy, z), new Vector3(0f, Rand(0f, 360f), 0f), 1f);
                for (int i = 0; i < 3; i++)
                    SpawnMeteor(new Vector3(Rand(-10f, 10f), cy + Rand(-5f, 5f), z + 20f + i * 18f), 0.8f, meteorMediumPrefab);
                return 70f;
            }
            case 5: // Meteor Shower: rocks of every size drifting across the lane.
            {
                for (int i = 0; i < 8; i++)
                {
                    GameObject p = i % 4 == 0 ? meteorLargePrefab : i % 2 == 0 ? meteorMediumPrefab : meteorSmallPrefab;
                    SpawnMeteor(new Vector3(Rand(-Box.x, Box.x), cy + Rand(-Box.y, Box.y), z + i * 12f), 3f, p);
                }
                return 100f;
            }
            default: // Crystal Canyon: big crystal rocks close in from both sides.
            {
                for (int i = 0; i < 4; i++)
                {
                    Put(crystalRockPrefab, new Vector3(-19f + i * 0.5f, cy + Rand(-4f, 4f), z + i * 30f), RandomEuler(), 1f);
                    Put(crystalRockPrefab, new Vector3(19f - i * 0.5f, cy + Rand(-4f, 4f), z + 15f + i * 30f), RandomEuler(), 1f);
                }
                CrystalLine(new Vector3(0f, cy, z), new Vector3(0f, cy, z + 110f), 10);
                if (crystalClusterPrefab != null) ObjectPool.Get(crystalClusterPrefab, new Vector3(0f, cy + 2f, z + 60f), Quaternion.identity);
                return 120f;
            }
        }
    }

    static Vector3 RandomEuler() => new Vector3(Rand(0f, 360f), Rand(0f, 360f), Rand(0f, 360f));

    static void Put(GameObject prefab, Vector3 pos, Vector3 euler, float scale)
    {
        if (prefab == null) return;
        GameObject go = ObjectPool.Get(prefab, pos, Quaternion.Euler(euler));
        if (go != null) go.transform.localScale = Vector3.one * scale;
    }

    void CrystalLine(Vector3 from, Vector3 to, int count)
    {
        if (crystalPrefab == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, count > 1 ? i / (float)(count - 1) : 0f);
            p.x = Mathf.Clamp(p.x, -Box.x, Box.x);
            p.y = Mathf.Clamp(p.y, BoxY - Box.y, BoxY + Box.y);
            ObjectPool.Get(crystalPrefab, p, Quaternion.identity);
        }
    }

    void SpawnMeteor(Vector3 pos, float drift, GameObject prefab = null)
    {
        if (prefab == null)
        {
            float r = UnityEngine.Random.value;
            prefab = r < 0.5f ? meteorSmallPrefab : r < 0.85f ? meteorMediumPrefab : meteorLargePrefab;
        }
        if (prefab == null) return;
        GameObject go = ObjectPool.Get(prefab, pos, UnityEngine.Random.rotation);
        SpaceRock rock = go != null ? go.GetComponent<SpaceRock>() : null;
        if (rock != null) rock.Push(new Vector3(-Mathf.Sign(pos.x) * Rand(0f, drift), Rand(-drift, drift) * 0.4f, 0f));
    }

    /// <summary>A short trail of crystals (or one cluster) somewhere in the lane where nothing can hurt the player.
    /// Tries a few spots and gives up quietly if the lane is busy.</summary>
    void ScatterCrystals()
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector3 start = new Vector3(Rand(-Box.x * 0.85f, Box.x * 0.85f), BoxY + Rand(-Box.y * 0.8f, Box.y * 0.8f), spawnZ);
            Vector3 end = start + new Vector3(Rand(-5f, 5f), Rand(-3f, 3f), Rand(20f, 35f));
            end.x = Mathf.Clamp(end.x, -Box.x, Box.x);
            end.y = Mathf.Clamp(end.y, BoxY - Box.y, BoxY + Box.y);
            if (Physics.CheckCapsule(start - Vector3.forward * 15f, end + Vector3.forward * 15f, safeRadius, hazardMask,
                                     QueryTriggerInteraction.Collide)) continue;
            if (crystalClusterPrefab != null && UnityEngine.Random.value < clusterChance)
                ObjectPool.Get(crystalClusterPrefab, (start + end) * 0.5f, Quaternion.identity);
            else
                CrystalLine(start, end, UnityEngine.Random.Range(4, 7));
            return;
        }
    }

    /// <summary>A power-up or repair kit floating in open lane space, away from anything harmful,
    /// usually with a short crystal trail leading to it. Repair kits come more often when health is low.</summary>
    void ScatterPickup()
    {
        if (scatteredPickups.Length == 0) return;
        GameObject prefab = scatteredPickups[UnityEngine.Random.Range(0, scatteredPickups.Length)];
        Health h = player != null ? player.GetComponent<Health>() : null;
        if (h != null && h.Fraction < 0.5f && UnityEngine.Random.value < 0.5f)
            foreach (GameObject p in scatteredPickups) if (p != null && p.name.Contains("Repair")) prefab = p;
        PlaceSafely(prefab, true);
    }

    /// <summary>Places a pickup in open lane space with nothing harmful nearby (optionally with a crystal trail).</summary>
    void PlaceSafely(GameObject prefab, bool trail)
    {
        if (prefab == null) return;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector3 at = new Vector3(Rand(-Box.x * 0.8f, Box.x * 0.8f), BoxY + Rand(-Box.y * 0.7f, Box.y * 0.7f), spawnZ);
            if (Physics.CheckCapsule(at - Vector3.forward * 20f, at + Vector3.forward * 20f, safeRadius, hazardMask,
                                     QueryTriggerInteraction.Collide)) continue;
            ObjectPool.Get(prefab, at, Quaternion.identity);
            if (trail && UnityEngine.Random.value < 0.6f) CrystalLine(at - new Vector3(0f, 0f, 30f), at - new Vector3(0f, 0f, 10f), 4);
            return;
        }
    }

    // ------------------------------------------------------------ scenery
    void SpawnScenery(float z)
    {
        if (crystalRockPrefab == null) return;
        GameObject go = ObjectPool.Get(crystalRockPrefab, OutsideBox(60f, 110f, z), Quaternion.Euler(RandomEuler()));
        if (go != null) go.transform.localScale = Vector3.one * Rand(0.6f, 1.4f);
    }

    Vector3 OutsideBox(float minSide, float maxSide, float z)
    {
        float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        bool sideways = UnityEngine.Random.value < 0.75f;
        if (sideways) return new Vector3(side * Rand(minSide, maxSide), BoxY + Rand(-40f, 45f), z);
        return new Vector3(Rand(-maxSide, maxSide), BoxY + side * Rand(minSide * 0.8f, maxSide), z);
    }
}
