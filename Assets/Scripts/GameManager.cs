using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(WaveManager))]
public class GameManager : MonoBehaviour
{
    private enum StartMode { StartScreen, Automatic, WaitForGate }
    private enum FightState { Waiting, Fighting, Victory, Defeat }

    [SerializeField] private StartMode startMode = StartMode.StartScreen;

    [SerializeField] private Transform playerSpawn;
    [SerializeField] private GameEndScreenController endScreen;

    private FightState state;
    private WaveManager waves;
    private IDamageable playerHealth;
    private PlayerHealth player;
    private float startingHealth;
    private float waveAnnouncementUntil;

    private GUIStyle textStyle;
    private static readonly Color Panel = new Color(0.05f, 0.07f, 0.10f, 0.94f);
    private static readonly Color Gold = new Color(1f, 0.79f, 0.40f);
    private static readonly Color Red = new Color(1f, 0.39f, 0.34f);

    private bool CanRetry => (state == FightState.Victory || state == FightState.Defeat)
        && gameObject.scene.buildIndex >= 0;

    private void Awake()
    {
        waves = GetComponent<WaveManager>();
        if (!waves.IsConfigured() || !waves.Player.TryGetComponent(out playerHealth))
        {
            Debug.LogError("Arena setup needs a player with health, a spawn point, and enemy prefabs.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        if (playerSpawn != null)
        {
            CharacterController body = waves.Player.GetComponent<CharacterController>();
            float offset = body != null ? (body.height * .5f - body.center.y) * waves.Player.localScale.y : 0f;
            waves.Player.SetPositionAndRotation(playerSpawn.position + Vector3.up * offset, playerSpawn.rotation);
            Physics.SyncTransforms();
        }

        player = waves.Player.GetComponent<PlayerHealth>();
        if (player != null) startingHealth = player.CurrentHealth;

        if (startMode == StartMode.StartScreen) SetPlayerControls(false);
        if (startMode == StartMode.Automatic) BeginFight();
    }

    public void BeginFight()
    {
        if (!isActiveAndEnabled || state != FightState.Waiting) return;
        state = FightState.Fighting;
        if (startMode == StartMode.StartScreen) SetPlayerControls(true);
    }

    private void Update()
    {
        if (state != FightState.Fighting) return;

        if (waves.Player == null || !waves.Player.gameObject.activeInHierarchy || !playerHealth.IsAlive)
        {
            EndFight(FightState.Defeat);
        }
        else if (!waves.HasActiveEnemy)
        {
            if (waves.WaveNumber == waves.WaveCount) EndFight(FightState.Victory);
            else
            {
                int previousWave = waves.WaveNumber;
                waves.SpawnNextWave();
                if (waves.WaveNumber != previousWave) waveAnnouncementUntil = Time.time + 2.6f;
            }
        }
    }

    private void EndFight(FightState result)
    {
        state = result;
        SetPlayerControls(false);
        if (endScreen != null)
        {
            if (result == FightState.Victory) endScreen.ShowVictory();
            else endScreen.ShowDefeat();
        }
        Debug.Log(result == FightState.Victory ? "Victory! All waves cleared." : "Defeat! The player was defeated.", this);
    }

    private void SetPlayerControls(bool active)
    {
        if (waves.Player == null) return;
        if (waves.Player.TryGetComponent(out PlayerMovement movement)) movement.enabled = active;
        if (waves.Player.TryGetComponent(out PlayerCombat combat)) combat.enabled = active;
        if (waves.Player.TryGetComponent(out TestPlayerMovement testMovement)) testMovement.enabled = active;
        if (waves.Player.TryGetComponent(out TestPlayerAttack testAttack)) testAttack.enabled = active;
    }

    public void Retry()
    {
        if (CanRetry) SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void OnGUI()
    {
        if (endScreen != null && endScreen.HasEnded) return;
        if (textStyle == null) textStyle = new GUIStyle(GUI.skin.label);

        // Scale the layout together so it fits smaller Game views.
        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0f) return;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        if (state == FightState.Fighting)
            DrawFightInfo(width);
        else if (state == FightState.Waiting && startMode == StartMode.WaitForGate)
            DrawBanner("Waiting for the gate");
        else
            DrawMenu(width, height);

        GUI.matrix = previous;
    }

    private void DrawFightInfo(float width)
    {
        if (waves.WaveNumber == 0)
        {
            DrawBanner("Gates opening");
            return;
        }
        DrawBanner(waves.EnemyName, $"WAVE {waves.WaveNumber} / {waves.WaveCount}");
        if (Time.time < waveAnnouncementUntil && Time.timeScale > 0f)
        {
            float xCenter = (width - 368f) / 2f;
            Fill(new Rect(xCenter, 108, 368, 78), Panel);
            Label(new Rect(xCenter, 112, 368, 26), $"WAVE {waves.WaveNumber} / {waves.WaveCount}", 18, Gold);
            Label(new Rect(xCenter, 138, 368, 40), waves.EnemyName, 27, Color.white);
        }

        EnemyHealth enemy = waves.CurrentEnemyHealth;
        if (enemy != null)
        {
            Fill(new Rect(24, 110, 316, 68), Panel);
            Fill(new Rect(24, 110, 5, 68), Gold);
            DrawHealthBar(44, 103, 276, enemy.CurrentHealth, enemy.MaxHealth);
        }

        if (player == null) return;
        float x = width - 284f;
        Fill(new Rect(x, 24, 260, 86), Panel);
        DrawHealthBar(x + 20, 32, 220, player.CurrentHealth, startingHealth);
    }

    private void DrawHealthBar(float x, float y, float width, float current, float maximum)
    {
        if (maximum <= 0f) return;
        Label(new Rect(x, y, width, 40), $"HP   {current:0.#} / {maximum:0.#}", 25, Color.white);
        Fill(new Rect(x, y + 47, width, 12), Color.black);
        float remaining = Mathf.Clamp01(current / maximum);
        Fill(new Rect(x, y + 47, width * remaining, 12), Red);
    }

    private void DrawBanner(string title, string wave = "")
    {
        Fill(new Rect(24, 24, 316, 86), Panel);
        Fill(new Rect(24, 24, 5, 86), Gold);
        Label(new Rect(24, 30, 316, 30), wave, 19, Gold);
        Label(new Rect(24, wave == "" ? 46 : 57, 316, 42), title, 28, Color.white);
    }

    private void DrawMenu(float width, float height)
    {
        bool start = state == FightState.Waiting;
        bool won = state == FightState.Victory;
        Color accent = state == FightState.Defeat ? Red : Gold;
        float panelHeight = start ? 380 : 300;
        Fill(new Rect(0, 0, width, height), new Color(0f, 0f, 0f, 0.48f));
        GUI.BeginGroup(new Rect((width - 640) / 2, (height - panelHeight) / 2, 640, panelHeight));
        Fill(new Rect(0, 0, 640, panelHeight), Panel);
        Fill(new Rect(0, 0, 640, 5), accent);

        string title = start ? "ARENA OF IRON" : won ? "VICTORY" : "DEFEAT";
        Label(new Rect(0, 32, 640, 72), title, 54, accent);
        if (start)
        {
            Label(new Rect(0, 108, 640, 40), $"Survive all {waves.WaveCount} waves to win.", 25, Color.white);
            Label(new Rect(0, 176, 640, 36), "WASD to move     /     Left click to attack", 22, Color.white);
            Label(new Rect(0, 213, 640, 36), "Hold right click to block or tap just before a hit to parry.", 20, Color.white);
        }
        else
        {
            string result = won ? $"You cleared all {waves.WaveCount} waves!" : $"Wave {waves.WaveNumber} of {waves.WaveCount}   /   {waves.EnemyName}";
            Label(new Rect(0, 112, 640, 46), result, 25, Color.white);
        }

        Rect button = new Rect(180, panelHeight - 96, 280, 60);
        if (start || CanRetry)
        {
            Fill(button, button.Contains(Event.current.mousePosition) ? Color.white : Gold);
            Label(button, start ? "Start Fight" : "Retry", 28, Color.black);
            if (GUI.Button(button, GUIContent.none, GUIStyle.none))
            {
                if (start) BeginFight();
                else Retry();
            }
        }
        GUI.EndGroup();
    }

    private void Label(Rect area, string text, int size, Color color)
    {
        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.fontStyle = FontStyle.Bold;
        textStyle.fontSize = size;
        textStyle.normal.textColor = color;
        GUI.Label(area, text, textStyle);
    }

    private static void Fill(Rect area, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
