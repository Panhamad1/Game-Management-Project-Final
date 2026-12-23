using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private EnemyController[] waves;

    private EnemyController currentEnemy;

    public Transform Player => player;
    public int WaveNumber { get; private set; }
    public string EnemyName { get; private set; }
    public EnemyHealth CurrentEnemyHealth { get; private set; }
    public int WaveCount => waves == null ? 0 : waves.Length;
    public bool HasActiveEnemy => currentEnemy != null;

    public bool IsConfigured()
    {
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
        Vector3 position = spawnPoint.position + Vector3.up * heightAboveGround;

        currentEnemy = Instantiate(prefab, position, spawnPoint.rotation);
        currentEnemy.SetTarget(player);
        CurrentEnemyHealth = currentEnemy.GetComponent<EnemyHealth>();

        if (player.TryGetComponent(out TestPlayerAttack testAttack))
        {
            testAttack.SetTarget(CurrentEnemyHealth);
        }

        WaveNumber++;
        Debug.Log($"Wave {WaveNumber}/{WaveCount}: {prefab.name}", this);
    }
}
