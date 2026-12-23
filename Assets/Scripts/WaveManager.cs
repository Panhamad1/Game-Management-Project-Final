using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private EnemyController[] waves;

    [SerializeField] private ArenaEntrance entrance;
    [SerializeField] private Transform entryTarget;

    private EnemyController currentEnemy;
    private bool enteringArena;
    private bool crossingBridge;

    public Transform Player => player;
    public int WaveNumber { get; private set; }
    public string EnemyName { get; private set; }
    public EnemyHealth CurrentEnemyHealth { get; private set; }
    public int WaveCount => waves == null ? 0 : waves.Length;
    public bool HasActiveEnemy => currentEnemy != null;

    public bool IsConfigured()
    {
        if (entrance != null && (entryTarget == null || entrance.enemySpawn == null || entrance.door == null || entrance.bridge == null)) return false;
        if (player == null || spawnPoint == null || WaveCount == 0) return false;

        foreach (EnemyController prefab in waves)
        {
            if (prefab == null || !prefab.TryGetComponent(out EnemyHealth _) ||
                !prefab.TryGetComponent(out CharacterController _)) return false;
        }

        return true;
    }

    public void SpawnNextWave()
    {
        if (HasActiveEnemy || WaveNumber >= WaveCount) return;
        if (entrance != null && !entrance.IsClosed) return;

        EnemyController prefab = waves[WaveNumber];
        EnemyName = prefab.name switch
        {
            "LightGladiator" => "Light Gladiator",
            "ShieldBearer" => "Shield Bearer",
            "ArenaChampion" => "Arena Champion",
            _ => prefab.name
        };

        // The spawn marker sits on the floor. The capsule's pivot is at its center.
        CharacterController body = prefab.GetComponent<CharacterController>();
        float heightAboveGround = (body.height * 0.5f - body.center.y) * prefab.transform.localScale.y;
        Transform spawn = entrance != null ? entrance.enemySpawn : spawnPoint;
        Vector3 position = spawn.position + Vector3.up * heightAboveGround;
        currentEnemy = Instantiate(prefab, position, spawn.rotation);

        if (entrance != null)
        {
            enteringArena = true;
            crossingBridge = false;
            currentEnemy.SetTarget(null);
            entrance.OpenEntrance();
        }
        else
        {
            currentEnemy.SetTarget(player);
        }

        CurrentEnemyHealth = currentEnemy.GetComponent<EnemyHealth>();

        if (player.TryGetComponent(out TestPlayerAttack testAttack))
        {
            testAttack.SetTarget(CurrentEnemyHealth);
        }

        WaveNumber++;
        Debug.Log($"Wave {WaveNumber}/{WaveCount}: {prefab.name}", this);
    }

    private void Update()
    {
        if (!enteringArena || !entrance.IsReady) return;

        if (!HasActiveEnemy || !CurrentEnemyHealth.IsAlive)
        {
            enteringArena = false;
            entrance.CloseEntrance();
            return;
        }

        if (!crossingBridge)
        {
            crossingBridge = true;
            currentEnemy.SetTarget(entryTarget);
        }

        // Give both fighters room on the arena side before pulling the bridge away.
        Vector3 inward = entryTarget.position - entrance.enemySpawn.position;
        inward.y = 0f;
        Vector3 crossingLine = entryTarget.position - inward.normalized * 2f;
        if (Vector3.Dot(currentEnemy.transform.position - crossingLine, inward) < 0f ||
            Vector3.Dot(player.position - crossingLine, inward) < 0f) return;

        enteringArena = false;
        currentEnemy.SetTarget(player);
        entrance.CloseEntrance();
    }
}
