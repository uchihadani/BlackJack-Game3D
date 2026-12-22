using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using TwentyThree.Application.Gameplay;
using TwentyThree.Domain.Gameplay;
using TwentyThree.Infrastructure.Configuration;
using TwentyThree.Infrastructure.Random;
using TwentyThree.Presentation.Dealer;
using TwentyThree.Presentation.Player;
using TwentyThree.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TwentyThree.Tests.PlayMode
{
    public sealed class DealerTablePlayModeTests
    {
        private DealerTable _table;
        private PlayerModeController _player;
        private IGameSession _game;
        private Animator _animator;
        private DealerControls _controls;

        private sealed class FixedSeed : IRunSeedProvider
        {
            private readonly int _seed;

            public FixedSeed(int seed) => _seed = seed;
            public int NextSeed() => _seed;
        }

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator DealPauseStandAndLeave()
        {
            yield return Sit(13);
            Assert.That(_animator.runtimeAnimatorController.animationClips, Has.Length.EqualTo(10));
            var pause = Object.FindAnyObjectByType<GameRoomMenuPresenter>();
            pause.Open();
            yield return null;
            Assert.That(_table.IsAnimating, Is.True);
            Assert.That(_controls.isActiveAndEnabled, Is.False);
            pause.Close();
            Time.timeScale = 3f;
            yield return Ready();
            Assert.That(EventSystem.current, Is.Not.Null);
            Press("Repartir");
            Assert.That(_game.Phase, Is.EqualTo(GamePhase.PlayerTurn));
            yield return Motion("Inicio_Mano");
            yield return Motion("Reparto_Cartas");
            yield return Ready();
            yield return Motion("Espera_decision_de_reparto");
            Assert.That(_table.GetComponent<DealerCards>().Count, Is.EqualTo(6));
            Assert.That(_game.ReadModel.DealerCards[2].IsHidden, Is.True);
            Assert.That(_game.ReadModel.VisibleDealerTotal, Is.Null);
            Press("Plantarse");
            yield return Motion("Aparicion_Carta");
            yield return Ready();
            yield return Motion("Estatico_aparicion_Carta");
            Assert.That(_game.DealerHoleCardRevealed, Is.True);
            Assert.That(_game.PendingContentDecision.TechnicalCode, Is.EqualTo("SC-04"));
            Assert.That(_game.ReadModel.Outcome, Is.Null);
            Press("Aceptar");
            yield return Ready();
            Assert.That(_game.Phase, Is.EqualTo(GamePhase.SpecialCardChoice));
            Assert.That(_table.transform.Find("Alternativa").gameObject.activeSelf, Is.True);
            Press("Carta A");
            yield return Ready();
            Assert.That(_game.ReadModel.Outcome, Is.Not.Null);
            Assert.That(_game.ObserverFailures, Is.Empty);
            Press("Otra mano");
            yield return Ready();
            yield return Motion("Idle");
            Assert.That(_table.GetComponent<DealerCards>().Count, Is.Zero);
            _player.ExitSeat();
            Assert.That(_controls.isActiveAndEnabled, Is.False);
            Assert.That(_table.IsAnimating, Is.False);
        }

        [UnityTest]
        public IEnumerator HitAndStandTriggerOppositeReactions()
        {
            yield return Sit(15);
            yield return Ready();
            Press("Repartir");
            yield return Ready();
            Press("Pedir");
            yield return Motion("Reparto_otra_carta_mas");
            yield return Motion("Risa_Dealer_pierdeJugador");
            Assert.That(_game.ReadModel.Outcome, Is.EqualTo(HandOutcome.Loss));
            Assert.That(_game.ReadModel.DealerCards[2].IsHidden, Is.True);
            yield return Ready();
            yield return Sit(15);
            yield return Ready();
            Press("Repartir");
            yield return Ready();
            Press("Plantarse");
            yield return Motion("Dealer_molesto_jugadorGana");
            Assert.That(_game.ReadModel.Outcome, Is.EqualTo(HandOutcome.NormalWin));
            yield return Ready();
            AssertVictoryBlue();
        }

        [UnityTest]
        public IEnumerator InitialTwentyThreeAlsoTriggersBlueReaction()
        {
            yield return Sit(10);
            yield return Ready();
            Press("Repartir");
            yield return Motion("Dealer_molesto_jugadorGana");
            Assert.That(_game.ReadModel.Outcome, Is.EqualTo(HandOutcome.InitialTwentyThree));
            yield return Ready();
            AssertVictoryBlue();
        }

        private void AssertVictoryBlue()
        {
            var properties = new MaterialPropertyBlock();
            _animator.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(properties);
            foreach (var name in new[] { "_Ember", "_Glove" })
            {
                Color color = properties.GetColor(name);
                Assert.That(color.r, Is.EqualTo(0.38f).Within(0.01f), name);
                Assert.That(color.g, Is.EqualTo(0.8f).Within(0.01f), name);
                Assert.That(color.b, Is.EqualTo(1f).Within(0.01f), name);
            }
        }

        [UnityTest]
        public IEnumerator RoomFeedbackPausesAndResetsEvenDuringTheStrike()
        {
            yield return Sit(10);
            _player.ExitSeat();
            var lamp = Object.FindAnyObjectByType<DealerRoomFeedback>().GetComponent<Light>();
            var glow = GameObject.Find("Resplandor del letrero").GetComponent<Light>();
            var chips = GameObject.Find("Fichas oscuras").transform;
            float tableRest = lamp.intensity;
            float signRest = glow.intensity;
            Vector3 chipsRest = chips.localPosition;
            Quaternion aim = lamp.transform.localRotation;

            // Keep the short impact visible even on slower test runners.
            float previousStep = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                Enter();
                yield return Ready();
                Press("Repartir");
                yield return Motion("Inicio_Mano");
                Assert.That(Quaternion.Angle(aim, lamp.transform.localRotation), Is.GreaterThan(1f));
                yield return Motion("Dealer_molesto_jugadorGana");
                for (int frame = 0; frame < 60 && chips.localPosition.y <= chipsRest.y + 0.03f; frame++)
                    yield return null;
                Vector3 raised = chips.localPosition;
                Assert.That(raised.y, Is.GreaterThan(chipsRest.y));
                Assert.That(glow.intensity, Is.LessThan(signRest));

                var pause = Object.FindAnyObjectByType<GameRoomMenuPresenter>();
                pause.Open();
                float frozen = lamp.intensity;
                yield return null;
                yield return null;
                Assert.That(chips.localPosition, Is.EqualTo(raised));
                Assert.That(lamp.intensity, Is.EqualTo(frozen));
                pause.Close();
                _player.ExitSeat();
                Assert.That(chips.localPosition, Is.EqualTo(chipsRest));
                Assert.That(lamp.intensity, Is.EqualTo(tableRest));
                Assert.That(glow.intensity, Is.EqualTo(signRest));
                Assert.That(Quaternion.Angle(aim, lamp.transform.localRotation), Is.LessThan(0.01f));
            }
            finally
            {
                Time.captureDeltaTime = previousStep;
            }
        }

        [UnityTest]
        public IEnumerator OfferSurvivesLeavingAndResumesTheSameDeal()
        {
            yield return Sit(0);
            yield return Ready();
            var lamp = Object.FindAnyObjectByType<DealerRoomFeedback>().GetComponent<Light>();
            float beforeOffer = lamp.intensity;
            Press("Repartir");
            yield return Motion("Aparicion_Carta");
            yield return Ready();
            Assert.That(_game.PendingContentDecision.TechnicalCode, Is.EqualTo("SC-03"));
            Assert.That(_table.transform.Find("Oferta").gameObject.activeSelf, Is.True);
            Assert.That(lamp.intensity, Is.LessThan(beforeOffer));
            _player.ExitSeat();
            Assert.That(_table.transform.Find("Oferta").gameObject.activeSelf, Is.False);
            Enter();
            yield return Ready();
            Assert.That(_table.GetComponent<DealerCards>().Count, Is.EqualTo(2));
            Press("Aceptar");
            yield return Ready();
            Assert.That(_game.ObserverFailures, Is.Empty);
            Assert.That(_table.GetComponent<DealerCards>().Count,
                Is.EqualTo(_game.ReadModel.PlayerCards.Count + _game.ReadModel.DealerCards.Count));
        }

        private IEnumerator Sit(int seed)
        {
            yield return SceneManager.LoadSceneAsync("10_GameRoom", LoadSceneMode.Single);
            yield return null;
            _table = Object.FindAnyObjectByType<DealerTable>();
            _player = Object.FindAnyObjectByType<PlayerModeController>();
            _animator = _table.GetComponentInChildren<Animator>();
            _controls = _table.GetComponentInChildren<DealerControls>(true);
            var config = ScriptableObject.CreateInstance<GameRulesConfiguration>();
            var factory = new GameSessionFactory(config.CreateRules(),
                new DeterministicCardShuffler(), new DeterministicRandomStreamFactory());
            Object.Destroy(config);
            var runs = new RunSessionController(factory, new FixedSeed(seed));
            _table.Configure(runs);
            _game = runs.StartNewRun();
            Time.timeScale = 3f;
            Enter();
            yield return Motion("Aparicion_Dealer");
        }

        private void Enter()
        {
            Assert.That(_player.TryEnterSeat(GameObject.Find("SeatAnchor").transform, null), Is.True);
        }

        private void Press(string label)
        {
            Button button = _controls.GetComponentsInChildren<Button>()
                .Single(b => b.GetComponentInChildren<TMP_Text>().text == label);
            button.onClick.Invoke();
        }

        private IEnumerator Motion(string name)
        {
            double end = Time.realtimeSinceStartupAsDouble + 8;
            while (true)
            {
                AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName(name) && state.normalizedTime >= 0.3f && !_animator.IsInTransition(0)) break;
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(end), name);
                yield return null;
            }

            var clip = _animator.GetCurrentAnimatorClipInfo(0).Single();
            Assert.That(clip.clip.name, Is.EqualTo(name));
            Assert.That(clip.weight, Is.GreaterThan(0.95f), name);
            var mesh = _animator.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(mesh.enabled, Is.True, name);
            var camera = _player.GetComponentInChildren<Camera>();
            foreach (Transform bone in mesh.bones)
            {
                Vector3 point = camera.WorldToViewportPoint(bone.position);
                Assert.That(point.z, Is.InRange(camera.nearClipPlane, camera.farClipPlane), bone.name);
                Assert.That(point.x, Is.InRange(0f, 1f), bone.name);
                Assert.That(point.y, Is.InRange(0f, 1f), bone.name);
            }
        }

        private IEnumerator Ready()
        {
            double end = Time.realtimeSinceStartupAsDouble + 8;
            while (!_controls.isActiveAndEnabled || _table.IsAnimating)
            {
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(end), "Waiting for table controls");
                yield return null;
            }
            yield return null;
        }
    }
}
