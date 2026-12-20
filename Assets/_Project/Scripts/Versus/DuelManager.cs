using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// DuelManager
// PURPOSE: Runs a Versus match: best of 3 rounds, 90 seconds each.
//          Both ships use the same stats and abilities (one Ship Data asset);
//          only the colour differs (green Player 1, orange Player 2). It places
//          them at their spawn points, counts down "3, 2, 1, FIGHT", and
//          decides each round: a destroyed ship loses; at time-out the
//          ship with more hull (as a percentage) wins; an exact tie goes to
//          15 s of sudden death. The round loser starts the next round
//          with 25 energy (a comeback help). After the match the Results
//          panel offers Rematch and Main Menu.
// ATTACH TO: Managers > Duel Manager (VersusArena). One per scene.
// SLOTS: the Duel Ship Data asset, both players' components, both spawn
//        points, both Duel Cameras, the Duel HUD and the Arena Pickup Spawner.
// =============================================================
public class DuelManager : MonoBehaviour
{
    [System.Serializable]
    public class Fighter
    {
        public DuelShipController ship;
        public Health health;
        public EnergyMeter energy;
        public AbilityEffects effects;
        public WeaponSystem weapon;
        public Transform spawnPoint;
        public DuelCamera duelCamera;
        public Color teamColor = Color.cyan;
        [HideInInspector] public int roundsWon;
    }

    [SerializeField] private ShipData shipData;
    [SerializeField] private Fighter player1 = new Fighter();
    [SerializeField] private Fighter player2 = new Fighter();
    [SerializeField] private DuelHUD hud;
    [SerializeField] private ArenaPickupSpawner pickupSpawner;
    [SerializeField] private GameObject shipExplosionPrefab;

    [Header("Rules")]
    [SerializeField, Min(1)] private int roundsToWin = 2;
    [SerializeField] private float roundTime = 90f;
    [SerializeField] private float suddenDeathTime = 15f;
    [SerializeField] private float loserStartEnergy = 25f;
    [SerializeField] private float pauseBetweenRounds = 3f;

    [Header("Scenes")]
    [SerializeField] private string menuScene = "MainMenu";

    public float TimeLeft { get; private set; }
    public int RoundNumber { get; private set; }
    public bool SuddenDeath { get; private set; }
    public bool Fighting { get; private set; }
    public Fighter Player1 => player1;
    public Fighter Player2 => player2;
    public int RoundsToWin => roundsToWin;

    private bool paused;
    private bool matchOver;

    void Awake()
    {
        Time.timeScale = 1f;
        if (shipData == null) return;
        if (player1.ship != null) player1.ship.Configure(shipData, player2.ship != null ? player2.ship.transform : null);
        if (player2.ship != null) player2.ship.Configure(shipData, player1.ship != null ? player1.ship.transform : null);
    }

    void OnEnable()
    {
        if (player1.health != null) player1.health.Died += OnShipDied;
        if (player2.health != null) player2.health.Died += OnShipDied;
    }

    void OnDisable()
    {
        if (player1.health != null) player1.health.Died -= OnShipDied;
        if (player2.health != null) player2.health.Died -= OnShipDied;
    }

    void Start()
    {
        AudioManager.PlayMusic(Music.Duel);
        StartCoroutine(RoundRoutine(null));
    }

    void Update()
    {
        if (!matchOver && PausePressed())
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            if (hud != null) hud.ShowPause(paused);
        }

        if (!Fighting) return;
        TimeLeft -= Time.deltaTime;
        if (TimeLeft > 0f) return;

        // Time out: more hull (as a percentage) wins.
        float a = player1.health.Fraction, b = player2.health.Fraction;
        if (Mathf.Abs(a - b) < 0.001f)
        {
            if (!SuddenDeath)
            {
                SuddenDeath = true;
                TimeLeft = suddenDeathTime;
                if (hud != null) hud.ShowCenter("SUDDEN DEATH", 2f);
                AudioManager.Play(Sfx.Warning);
                return;
            }
            EndRound(null);   // still tied: a draw, replay the round
            return;
        }
        EndRound(a > b ? player1 : player2);
    }

    bool PausePressed()
    {
        PlayerInputReader i1 = player1.ship != null ? player1.ship.GetComponent<PlayerInputReader>() : null;
        PlayerInputReader i2 = player2.ship != null ? player2.ship.GetComponent<PlayerInputReader>() : null;
        return (i1 != null && i1.PausePressed) || (i2 != null && i2.PausePressed);
    }

    void OnShipDied(Health h)
    {
        if (!Fighting) return;
        Fighter loser = h == player1.health ? player1 : player2;
        if (shipExplosionPrefab != null) ObjectPool.Get(shipExplosionPrefab, loser.ship.transform.position, Quaternion.identity);
        AudioManager.Play(Sfx.ExplosionLarge);
        loser.health.SetVisible(false);
        EndRound(Other(loser));
    }

    Fighter Other(Fighter f) => f == player1 ? player2 : player1;

    void EndRound(Fighter winner)
    {
        Fighting = false;
        SetControls(false);
        if (pickupSpawner != null) pickupSpawner.Running = false;
        if (winner != null) winner.roundsWon++;
        // Match point plays the bigger Victory Sting instead (AfterRoundRoutine).
        if (winner != null && winner.roundsWon < roundsToWin) AudioManager.Play(Sfx.RoundWin);
        StartCoroutine(AfterRoundRoutine(winner));
    }

    IEnumerator AfterRoundRoutine(Fighter winner)
    {
        // A short slow-motion beat on the finishing blow.
        Time.timeScale = 0.35f;
        if (hud != null) hud.ShowCenter(winner == null ? "DRAW" : (winner == player1 ? "PLAYER 1" : "PLAYER 2") + " WINS THE ROUND", 3f);
        yield return new WaitForSecondsRealtime(1.2f);
        if (!paused) Time.timeScale = 1f;

        if (winner != null && winner.roundsWon >= roundsToWin)
        {
            matchOver = true;
            AudioManager.Play(Sfx.VictorySting);
            yield return new WaitForSeconds(1f);
            if (hud != null) hud.ShowResults(winner == player1 ? 1 : 2, player1.roundsWon, player2.roundsWon);
            yield break;
        }

        yield return new WaitForSeconds(pauseBetweenRounds - 1.2f);
        StartCoroutine(RoundRoutine(winner != null ? Other(winner) : null));
    }

    IEnumerator RoundRoutine(Fighter previousLoser)
    {
        RoundNumber++;
        SuddenDeath = false;
        TimeLeft = roundTime;

        ResetFighter(player1, previousLoser == player1);
        ResetFighter(player2, previousLoser == player2);
        if (pickupSpawner != null) pickupSpawner.Clear();

        if (hud != null) hud.ShowCenter("ROUND " + RoundNumber, 1.2f);
        yield return new WaitForSeconds(1.3f);
        for (int i = 3; i >= 1; i--)
        {
            if (hud != null) hud.ShowCenter(i.ToString(), 0.9f);
            AudioManager.Play(Sfx.CountdownBeep);
            yield return new WaitForSeconds(1f);
        }
        if (hud != null) hud.ShowCenter("FIGHT!", 1f);
        AudioManager.Play(Sfx.Go);

        Fighting = true;
        SetControls(true);
        if (pickupSpawner != null) pickupSpawner.Running = true;
    }

    void ResetFighter(Fighter f, bool lostLastRound)
    {
        if (f.ship == null) return;
        if (f.effects != null) f.effects.StopAll();
        if (f.weapon != null) f.weapon.SetTrigger(false);
        f.health.Revive(0f);
        f.ship.ResetForRound(f.spawnPoint != null ? f.spawnPoint.position : f.ship.transform.position);
        if (f.energy != null) f.energy.SetEnergy(lostLastRound ? loserStartEnergy : 0f);
        if (f.duelCamera != null) f.duelCamera.Snap();
    }

    void SetControls(bool on)
    {
        if (player1.ship != null) player1.ship.ControlsEnabled = on;
        if (player2.ship != null) player2.ship.ControlsEnabled = on;
        if (player1.energy != null) player1.energy.Gaining = on;
        if (player2.energy != null) player2.energy.Gaining = on;
    }

    // ---------------- Buttons on the Results and Pause panels ----------------
    public void Rematch()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }

    public void Resume()
    {
        paused = false;
        Time.timeScale = 1f;
        if (hud != null) hud.ShowPause(false);
    }
}
