using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(WaveManager))]
public class GameManager : MonoBehaviour
{
    [SerializeField] private bool startAutomatically = true;

    private enum FightState { Waiting, Fighting, Victory, Defeat }

    private FightState state;
    private WaveManager waves;
    private IDamageable playerHealth;
    private GUIStyle statusStyle;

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
        if (startAutomatically) BeginFight();
    }

    public void BeginFight()
    {
        if (!isActiveAndEnabled || state != FightState.Waiting) return;
        state = FightState.Fighting;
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
            else waves.SpawnNextWave();
        }
    }

    private void EndFight(FightState result)
    {
        state = result;
        if (waves.Player != null)
        {
            if (waves.Player.TryGetComponent(out PlayerMovement movement)) movement.enabled = false;
            if (waves.Player.TryGetComponent(out PlayerCombat combat)) combat.enabled = false;
            if (waves.Player.TryGetComponent(out TestPlayerMovement testMovement)) testMovement.enabled = false;
            if (waves.Player.TryGetComponent(out TestPlayerAttack testAttack)) testAttack.enabled = false;
        }

        Debug.Log(result == FightState.Victory ? "Victory! All waves cleared." : "Defeat! The player was defeated.", this);
    }

    public void Retry()
    {
        if (state != FightState.Victory && state != FightState.Defeat) return;

        Scene scene = gameObject.scene;
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
        }
    }

    private void OnGUI()
    {
        if (statusStyle == null)
        {
            statusStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22
            };
        }

        const float width = 220f;
        float x = (Screen.width - width) / 2f;
        string label = state switch
        {
            FightState.Waiting => "Waiting for the gate",
            FightState.Victory => "Victory!",
            FightState.Defeat => "Defeat!",
            _ => $"Wave {waves.WaveNumber}/{waves.WaveCount}"
        };

        GUI.Box(new Rect(x, 110f, width, 42f), label, statusStyle);
        bool finished = state == FightState.Victory || state == FightState.Defeat;
        if (finished && gameObject.scene.buildIndex >= 0 &&
            GUI.Button(new Rect(x, 158f, width, 34f), "Retry"))
        {
            Retry();
        }
    }
}
