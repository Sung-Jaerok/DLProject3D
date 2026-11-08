using UnityEngine;

namespace SampleGame.SPuzzle
{
    [DisallowMultipleComponent]
    public sealed class SPuzzleBootstrap : MonoBehaviour
    {
        private const float CameraVerticalPosition = -1.3f;
        private const float CameraDepth = -10f;
        private const float CameraOrthographicSize = 5.7f;

        private static readonly Color CameraBackground =
            new(0.045f, 0.065f, 0.1f);

        private void Start()
        {
            SPuzzleMapDefinition map =
                SPuzzleMapDefinition.CreateStage(1);
            var state = new SPuzzleGameState(map);
            var movementService = new SPuzzleMovementService(state);
            var stageController = new SPuzzleStageController(state);

            ConfigureCamera();

            SPuzzleView view = gameObject.AddComponent<SPuzzleView>();
            view.Initialize(state);

            SPuzzleCommandExecutor commandExecutor =
                GetComponent<SPuzzleCommandExecutor>();

            if (commandExecutor == null)
            {
                commandExecutor =
                    gameObject.AddComponent<SPuzzleCommandExecutor>();
            }

            commandExecutor.Initialize(state, movementService, view);

            SPuzzleInput input = gameObject.AddComponent<SPuzzleInput>();
            input.Initialize(commandExecutor);

            SPuzzleHazardController hazardController =
                gameObject.AddComponent<SPuzzleHazardController>();
            hazardController.Initialize(view, stageController);

            SPuzzleNaturalLanguageUI naturalLanguageUI =
                GetComponent<SPuzzleNaturalLanguageUI>();

            if (naturalLanguageUI == null)
            {
                naturalLanguageUI =
                    gameObject.AddComponent<SPuzzleNaturalLanguageUI>();
            }

            naturalLanguageUI.Initialize(
                commandExecutor,
                stageController,
                hazardController);
        }

        private static void ConfigureCamera()
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
            {
                return;
            }

            mainCamera.transform.position = new Vector3(
                0f,
                CameraVerticalPosition,
                CameraDepth);
            mainCamera.orthographic = true;
            mainCamera.orthographicSize = CameraOrthographicSize;
            mainCamera.backgroundColor = CameraBackground;
        }
    }
}
