using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupCinemachineCamera
{
    private const string ScenePath = "Assets/Scenes/PlayerTest.unity";

    [MenuItem("Tools/Arena of Iron/Setup Third-Person Camera")]
    public static void Setup()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var player = GameObject.Find("Player");
        var mainCam = Camera.main;

        if (player == null || mainCam == null)
        {
            Debug.LogError("Player or Main Camera not found in " + ScenePath);
            return;
        }

        if (mainCam.GetComponent<CinemachineBrain>() == null)
            mainCam.gameObject.AddComponent<CinemachineBrain>();

        var existing = GameObject.Find("ThirdPersonCamera");
        if (existing != null)
            Object.DestroyImmediate(existing);

        var camObj = new GameObject("ThirdPersonCamera");
        var cmCam = camObj.AddComponent<CinemachineCamera>();
        cmCam.Target.TrackingTarget = player.transform;

        var orbital = camObj.AddComponent<CinemachineOrbitalFollow>();
        orbital.Radius = 4.5f;
        orbital.TargetOffset = new Vector3(0.45f, 1.65f, 0f);
        orbital.VerticalAxis.Range = new Vector2(-10f, 45f);
        orbital.VerticalAxis.Center = 15f;
        orbital.VerticalAxis.Value = 15f;
        orbital.TrackerSettings.PositionDamping = new Vector3(0.08f, 0.12f, 0.08f);

        var composer = camObj.AddComponent<CinemachineRotationComposer>();
        composer.TargetOffset = new Vector3(0.45f, 1.45f, 0f);
        composer.Damping = new Vector2(0.06f, 0.06f);

        var inputController = camObj.AddComponent<CinemachineInputAxisController>();
        inputController.SynchronizeControllers();
        foreach (var controller in inputController.Controllers)
        {
            if (controller.Name == "Look Orbit X")
                controller.Input.Gain = 0.2f;
            else if (controller.Name == "Look Orbit Y")
                controller.Input.Gain = -0.12f;

            controller.Driver.AccelTime = 0f;
            controller.Driver.DecelTime = 0f;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("CINEMACHINE SETUP COMPLETE: ThirdPersonCamera wired to Player in " + ScenePath);
    }
}
