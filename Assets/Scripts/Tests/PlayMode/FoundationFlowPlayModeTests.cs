using System.Collections;
using NUnit.Framework;
using TwentyThree.Bootstrap;
using TwentyThree.Domain.Economy;
using TwentyThree.Presentation.Camera;
using TwentyThree.Presentation.Dealer;
using TwentyThree.Presentation.Input;
using TwentyThree.Presentation.Movement;
using TwentyThree.Presentation.Player;
using TwentyThree.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TwentyThree.Tests.PlayMode
{
    public sealed class FoundationFlowPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            ApplicationBootstrap bootstrap = Object.FindAnyObjectByType<ApplicationBootstrap>(FindObjectsInactive.Include);
            if (bootstrap != null)
            {
                Object.Destroy(bootstrap.gameObject);
                yield return null;
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            ApplicationBootstrap bootstrap = Object.FindAnyObjectByType<ApplicationBootstrap>(FindObjectsInactive.Include);
            if (bootstrap != null)
            {
                Object.Destroy(bootstrap.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BootstrapLoadsMainMenu()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitForScene("01_MainMenu");

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("01_MainMenu"));
            Assert.That(GameObject.Find("NewRunButton"), Is.Not.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("NewRunButton"));
        }

        [UnityTest]
        public IEnumerator NewRunButtonLoadsGameRoom()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitForScene("01_MainMenu");

            Button newRunButton = GameObject.Find("NewRunButton").GetComponent<Button>();
            newRunButton.onClick.Invoke();
            yield return WaitForScene("10_GameRoom");

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("10_GameRoom"));
            Assert.That(Object.FindObjectsByType<UnityEngine.Camera>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            ApplicationBootstrap bootstrap = Object.FindAnyObjectByType<ApplicationBootstrap>(FindObjectsInactive.Include);
            Assert.That(bootstrap.RunSessionController.Current, Is.Not.Null);
            Assert.That(bootstrap.RunSessionController.Current.AvailableMoney, Is.EqualTo(Money.FromCoins(50)));
            Assert.That(bootstrap.RunSessionController.Current.RemainingDebt, Is.EqualTo(Money.FromCoins(200)));
            Assert.That(bootstrap.RunSessionController.Current.CurrentCycleNumber, Is.EqualTo(1));
            Assert.That(bootstrap.RunSessionController.Current.CurrentRoundNumber, Is.EqualTo(1));

            PlayerModeController player = Object.FindAnyObjectByType<PlayerModeController>();
            DealerTable table = Object.FindAnyObjectByType<DealerTable>();
            DealerControls controls = table.GetComponentInChildren<DealerControls>(true);
            Assert.That(player.TryEnterSeat(GameObject.Find("SeatAnchor").transform, null), Is.True);
            yield return new WaitForSeconds(1.8f);
            Assert.That(controls.isActiveAndEnabled, Is.True);
            Assert.That(table.IsAnimating, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponent<Button>(), Is.Not.Null);
            Assert.That(bootstrap.RunSessionController.Current.HasLockedBet, Is.False);
        }

        [UnityTest]
        public IEnumerator PixelViewportKeepsSquarePixelsAndRestoresTheOriginalTarget()
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;

            PixelViewport viewport = Object.FindAnyObjectByType<PixelViewport>();
            RawImage display = viewport.GetComponent<RawImage>();
            UnityEngine.Camera camera = Object.FindAnyObjectByType<UnityEngine.Camera>();
            RectTransform rect = display.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.sizeDelta = new Vector2(1440f, 1080f);
            Assert.That(display.texture, Is.SameAs(camera.targetTexture));
            Assert.That(camera.targetTexture.width, Is.EqualTo(360));
            Assert.That(camera.targetTexture.height, Is.EqualTo(270));
            Assert.That(camera.targetTexture.filterMode, Is.EqualTo(FilterMode.Point));

            rect.sizeDelta = new Vector2(2560f, 1080f);
            Assert.That(camera.targetTexture.width, Is.EqualTo(640));
            Assert.That(display.texture, Is.SameAs(camera.targetTexture));
            viewport.enabled = false;
            Assert.That(camera.targetTexture.width, Is.EqualTo(480));
            Assert.That(display.texture, Is.SameAs(camera.targetTexture));
        }

        [UnityTest]
        public IEnumerator CameraDoesNotRotateWithoutLookInput()
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;

            FirstPersonLookController look = Object.FindAnyObjectByType<FirstPersonLookController>();
            Transform player = look.transform;
            Transform pivot = player.Find("CameraPivot");
            Quaternion initialBodyRotation = player.rotation;
            Quaternion initialPivotRotation = pivot.localRotation;

            for (int frame = 0; frame < 30; frame++)
            {
                yield return null;
            }

            Assert.That(Quaternion.Angle(initialBodyRotation, player.rotation), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(initialPivotRotation, pivot.localRotation), Is.LessThan(0.001f));
        }

        [UnityTest]
        public IEnumerator PlayerUsesAnIsolatedRuntimeInputAsset()
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;

            InputContextController input = Object.FindAnyObjectByType<InputContextController>();
            Assert.That(input.Actions, Is.Not.Null);
            Assert.That(input.Actions, Is.Not.SameAs(InputSystem.actions));
            Assert.That(input.Actions.FindActionMap("Exploration").enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator SeatTransitionDisablesControlAndRestoresExplorationAtExitAnchor()
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;

            PlayerModeController modes = Object.FindAnyObjectByType<PlayerModeController>();
            InputContextController input = modes.GetComponent<InputContextController>();
            FirstPersonMovementController movement = modes.GetComponent<FirstPersonMovementController>();
            FirstPersonLookController look = modes.GetComponent<FirstPersonLookController>();
            Transform seat = GameObject.Find("SeatAnchor").transform;
            Transform exit = GameObject.Find("ExitAnchor").transform;
            Transform pivot = modes.transform.Find("CameraPivot");
            Quaternion standingPitch = pivot.localRotation;
            GameObject crosshair = GameObject.Find("Crosshair");
            Assert.That(crosshair, Is.Not.Null);

            Assert.That(modes.TryEnterSeat(seat, exit), Is.True);
            Assert.That(modes.CurrentMode, Is.EqualTo(PlayerControlMode.SeatedAtTable));
            Assert.That(input.CurrentContext, Is.EqualTo(TwentyThree.Application.Input.ControlContext.Table));
            Assert.That(movement.MovementEnabled, Is.False);
            Assert.That(look.LookEnabled, Is.False);
            Assert.That(pivot.localPosition.y, Is.EqualTo(3.55f).Within(0.001f));
            Assert.That(pivot.localEulerAngles.x, Is.EqualTo(19f).Within(0.01f));
            Assert.That(crosshair.activeSelf, Is.False);
            GameRoomMenuPresenter pause = Object.FindAnyObjectByType<GameRoomMenuPresenter>();
            pause.Open();
            pause.Close();
            Assert.That(modes.CurrentMode, Is.EqualTo(PlayerControlMode.SeatedAtTable));
            Assert.That(crosshair.activeSelf, Is.False);
            Assert.That(pivot.localEulerAngles.x, Is.EqualTo(19f).Within(0.01f));

            modes.ExitSeat();
            Assert.That(modes.CurrentMode, Is.EqualTo(PlayerControlMode.Exploration));
            Assert.That(input.CurrentContext, Is.EqualTo(TwentyThree.Application.Input.ControlContext.Exploration));
            Assert.That(Vector3.Distance(modes.transform.position, exit.position), Is.LessThan(0.001f));
            Assert.That(movement.MovementEnabled, Is.True);
            Assert.That(look.LookEnabled, Is.True);
            Assert.That(pivot.localPosition.y, Is.EqualTo(4.6f).Within(0.001f));
            Assert.That(Quaternion.Angle(pivot.localRotation, standingPitch), Is.LessThan(0.05f));
            Assert.That(crosshair.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator ScannerFindsAndExecutesTheSeatInteraction()
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;

            PlayerModeController modes = Object.FindAnyObjectByType<PlayerModeController>();
            TwentyThree.Presentation.Interaction.InteractionScanner scanner =
                modes.GetComponent<TwentyThree.Presentation.Interaction.InteractionScanner>();
            CharacterController controller = modes.GetComponent<CharacterController>();

            controller.enabled = false;
            modes.transform.SetPositionAndRotation(
                new Vector3(-0.287f, 3.02f, 33f),
                Quaternion.Euler(0f, 180f, 0f));
            controller.enabled = true;
            Physics.SyncTransforms();

            UnityEngine.Camera playerCamera = Object.FindAnyObjectByType<UnityEngine.Camera>();
            BoxCollider interactionCollider = GameObject.Find("TableInteraction").GetComponent<BoxCollider>();
            Assert.That(playerCamera.transform.position.y, Is.EqualTo(7.62f).Within(0.001f));
            Assert.That(interactionCollider.isTrigger, Is.True);
            Assert.That(interactionCollider.bounds.min.y, Is.LessThan(playerCamera.transform.position.y));
            Assert.That(interactionCollider.bounds.max.y, Is.GreaterThan(playerCamera.transform.position.y));

            scanner.RefreshFocus();
            Assert.That(scanner.HasFocus, Is.True);
            Assert.That(scanner.CurrentPrompt, Does.Contain("Sentarse"));
            Assert.That(scanner.TryInteract(), Is.True);
            Assert.That(modes.CurrentMode, Is.EqualTo(PlayerControlMode.SeatedAtTable));
        }

        [UnityTest]
        public IEnumerator PauseSwitchesToUiAndRestoresThePreviousMode()
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;

            GameRoomMenuPresenter pause = Object.FindAnyObjectByType<GameRoomMenuPresenter>();
            PlayerModeController modes = Object.FindAnyObjectByType<PlayerModeController>();

            pause.Open();
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(modes.CurrentMode, Is.EqualTo(PlayerControlMode.UserInterface));
            Assert.That(Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include).gameObject.activeSelf, Is.True);

            pause.Close();
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(modes.CurrentMode, Is.EqualTo(PlayerControlMode.Exploration));
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            // Batch mode can advance hundreds of frames while Unity is still reading scene assets.
            const double timeoutSeconds = 5;
            double deadline = Time.realtimeSinceStartupAsDouble + timeoutSeconds;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                if (SceneManager.GetActiveScene().name == sceneName)
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"Scene '{sceneName}' did not load within {timeoutSeconds} seconds.");
        }
    }
}
