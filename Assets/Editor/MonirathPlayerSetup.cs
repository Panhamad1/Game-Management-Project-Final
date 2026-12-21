using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class MonirathPlayerSetup
{
    private const string ScenePath = "Assets/Scenes/PlayerTest.unity";
    private static int stage;
    private static Keyboard keyboard;
    private static Mouse mouse;
    private static Vector3 start;
    private static float until;
    private static int regressionFailures;
    private static bool staminaReturnedWhileHeld;

    static MonirathPlayerSetup()
    {
        if (SessionState.GetBool("MonirathPlayerTest", false))
            EditorApplication.playModeStateChanged += OnPlayMode;
    }

    public static void Run()
    {
        stage = 0;
        regressionFailures = 0;
        staminaReturnedWhileHeld = false;
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("MonirathPlayerTest", true);
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode)
            return;

        // Batch mode has no focused Game view. Keep synthetic input in the player loop.
        Application.runInBackground = true;
        var settings = UnityEngine.Object.Instantiate(InputSystem.settings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        InputSystem.settings = settings;
        GameObject.Find("Player").AddComponent<PlayerPlayModeDriver>().CheckFrame = Verify;
    }

    private static void Verify()
    {
        try
        {
            var player = GameObject.Find("Player");
            var combat = player.GetComponent<PlayerCombat>();
            var health = player.GetComponent<PlayerHealth>();
            switch (stage)
            {
                case 0:
                    Require(health.CurrentHealth == 100f && combat.CurrentStamina == 100f, "Initial health and stamina");
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    mouse = InputSystem.AddDevice<Mouse>();
                    start = player.transform.position;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    InputSystem.Update();
                    until = Time.time + 0.25f;
                    break;
                case 1:
                    if (Time.time < until) return;
                    var movement = new SerializedObject(player.GetComponent<PlayerMovement>());
                    var move = movement.FindProperty("moveAction").objectReferenceValue as InputActionReference;
                    Require(move?.action?.enabled == true, "Move action is assigned and enabled");
                    Require(keyboard.wKey.isPressed, "Synthetic W reaches the keyboard");
                    Require(move.action.ReadValue<Vector2>().y > 0f, "W reaches the Move action");
                    Require(player.transform.position.z > start.z + 0.2f, "W moves the player forward");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                    InputSystem.Update();
                    break;
                case 2:
                    if (combat.CurrentStamina == 100f)
                    {
                        if (Time.time < until + 1f) return;
                        throw new Exception("Left-click did not trigger attack");
                    }
                    Require(combat.CurrentStamina == 85f, "Left-click attacks and spends stamina");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    InputSystem.Update();
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                    InputSystem.Update();
                    CheckRegression(combat.CurrentStamina == 85f, "Attack cooldown prevents instant second attack");
                    bool parried = false;
                    Action onParry = () => parried = true;
                    combat.OnParrySuccess += onParry;
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
                    InputSystem.Update();
                    float beforeParry = health.CurrentHealth;
                    health.TakeDamage(10f);
                    combat.OnParrySuccess -= onParry;
                    CheckRegression(health.CurrentHealth == beforeParry && parried,
                        "Parry cancels damage and fires OnParrySuccess before the next combat Update");
                    until = Time.time + 1f;
                    break;
                case 3:
                    if (!combat.IsBlocking && Time.time < until) return;
                    Require(combat.IsBlocking && combat.CurrentStamina < 85f, "Right-click blocks and drains stamina");
                    // Let the remaining checks run even if same-frame parry has regressed.
                    if (regressionFailures > 0)
                        combat.TryParry();
                    float beforeBlock = health.CurrentHealth;
                    health.TakeDamage(10f);
                    CheckRegression(health.CurrentHealth == beforeBlock - 3f,
                        "A second hit on the same press is blocked and cannot be parried");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    InputSystem.Update();
                    until = Time.time + 1.4f;
                    break;
                case 4:
                    if (Time.time < until) return;
                    Require(!combat.IsBlocking && combat.CurrentStamina > 85f, "Stamina regenerates after block release");
                    var combatSettings = new SerializedObject(combat);
                    combatSettings.FindProperty("blockStaminaDrainPerSec").floatValue = 1e8f;
                    combatSettings.ApplyModifiedPropertiesWithoutUndo();
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
                    InputSystem.Update();
                    until = Time.time + 0.1f;
                    break;
                case 5:
                    if (Time.time < until) return;
                    CheckRegression(!combat.IsBlocking && combat.CurrentStamina == 0f,
                        $"Block ends when the next drain exhausts stamina (blocking={combat.IsBlocking}, stamina={combat.CurrentStamina})");
                    until = Time.time + 1.4f;
                    break;
                case 6:
                    staminaReturnedWhileHeld |= combat.IsBlocking || combat.CurrentStamina > 0f;
                    if (Time.time < until) return;
                    CheckRegression(!staminaReturnedWhileHeld,
                        "Holding block after exhaustion keeps stamina at zero through the regeneration delay");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    InputSystem.Update();
                    until = Time.time + 0.25f;
                    break;
                case 7:
                    if (Time.time < until) return;
                    Require(!combat.IsBlocking && combat.CurrentStamina > 0f,
                        "Releasing exhausted block allows stamina to recover");
                    bool died = false;
                    health.OnDied += () => died = true;
                    health.TakeDamage(float.NaN);
                    CheckRegression(!float.IsNaN(health.CurrentHealth) && !health.IsDead,
                        "NaN damage is ignored");
                    health.TakeDamage(100f);
                    Require(health.IsDead && died, "Zero health signals death");
                    CheckRegression(!player.GetComponent<PlayerMovement>().enabled && !combat.enabled,
                        "Death disables movement and combat");
                    SessionState.EraseBool("MonirathPlayerTest");
                    Debug.Log($"PLAYER PLAY MODE REGRESSION FAILURES: {regressionFailures}");
                    EditorApplication.Exit(regressionFailures == 0 ? 0 : 1);
                    break;
            }
            stage++;
        }
        catch (Exception error)
        {
            SessionState.EraseBool("MonirathPlayerTest");
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void CheckRegression(bool condition, string description)
    {
        if (condition)
        {
            Debug.Log("PLAYER CHECK: " + description);
            return;
        }

        regressionFailures++;
        Debug.LogError("PLAYER REGRESSION FAILED: " + description);
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        Debug.Log("PLAYER CHECK: " + description);
    }
}
