using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private EnemyController[] waves;

    [SerializeField] private ArenaEntrance[] entrances;
    [SerializeField] private Transform entryTarget;

    private EnemyController currentEnemy;
    private ArenaEntrance nextEntrance;
    private ArenaEntrance activeEntrance;

    public Transform Player => player;
    public int WaveNumber { get; private set; }
    public string EnemyName { get; private set; }
    public EnemyHealth CurrentEnemyHealth { get; private set; }
    public int WaveCount => waves == null ? 0 : waves.Length;
    public bool HasActiveEnemy => currentEnemy != null;

    private bool UsesEntrances => entrances != null && entrances.Length > 0;

    public bool IsConfigured()
    {
        if (player == null || WaveCount == 0) return false;
        if (!UsesEntrances && spawnPoint == null) return false;
        if (UsesEntrances && entryTarget == null) return false;
        if (UsesEntrances)
        {
            foreach (ArenaEntrance entrance in entrances)
            {
                if (entrance == null || entrance.enemySpawn == null ||
                    entrance.door == null || entrance.bridge == null) return false;
            }
        }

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
        if (UsesEntrances)
        {
            if (nextEntrance == null)
            {
                // Open the chambers once so later waves can use any entrance.
                if (WaveNumber == 0)
                {
                    foreach (ArenaEntrance entrance in entrances) entrance.OpenEntrance();
                }

                nextEntrance = entrances[WaveNumber == 0 ? 0 : Random.Range(0, entrances.Length)];
            }
            if (!nextEntrance.IsReady) return;
        }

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
        Transform spawn = nextEntrance != null ? nextEntrance.enemySpawn : spawnPoint;
        Vector3 position = spawn.position + Vector3.up * heightAboveGround;
        currentEnemy = Instantiate(prefab, position, spawn.rotation);

        activeEntrance = nextEntrance;
        nextEntrance = null;
        currentEnemy.SetTarget(activeEntrance != null ? entryTarget : player);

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
        if (activeEntrance == null || !HasActiveEnemy || !CurrentEnemyHealth.IsAlive) return;

        // Keep the enemy on a straight route across the bridge before it chases the player.
        Vector3 fromCenter = currentEnemy.transform.position - entryTarget.position;
        fromCenter.y = 0f;
        if (fromCenter.sqrMagnitude > 13f * 13f) return;

        currentEnemy.SetTarget(player);
        activeEntrance = null;
    }
}
