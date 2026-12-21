using System.Collections;
using System.Collections.Generic;
using TwentyThree.Application.Gameplay;
using TwentyThree.Domain.Cards;
using TwentyThree.Domain.Gameplay;
using TwentyThree.Presentation.Player;
using UnityEngine;

namespace TwentyThree.Presentation.Dealer
{
    public sealed class DealerTable : MonoBehaviour, IRunSessionConsumer
    {
        [SerializeField] private PlayerModeController player;
        [SerializeField] private DealerActor actor;
        [SerializeField] private DealerCards cards;
        [SerializeField] private DealerControls controls;

        private IRunSessionController _runs;
        private IGameSession _session;
        private GameSessionReadModel _shown;
        private GameSessionReadModel _pending;
        private bool _seated;
        private bool _busy;

        public bool IsAnimating => _busy;

        public void Configure(IRunSessionController runs)
        {
            if (_runs != null) _runs.SessionChanged -= Bind;
            _runs = runs;
            if (isActiveAndEnabled)
            {
                _runs.SessionChanged += Bind;
                Bind(_runs.Current);
            }
        }

        private void OnEnable()
        {
            controls.gameObject.SetActive(false);
            controls.CommandCompleted += Refresh;
            player.ModeChanged += OnModeChanged;
            if (_runs != null) Configure(_runs);
            OnModeChanged(player.CurrentMode);
        }

        private void OnDisable()
        {
            player.ModeChanged -= OnModeChanged;
            controls.CommandCompleted -= Refresh;
            if (_runs != null) _runs.SessionChanged -= Bind;
            _seated = false;
            Bind(null);
        }

        private void Bind(IGameSession session)
        {
            if (_session != null) _session.ReadModelChanged -= Queue;
            _session = session;
            if (_session != null) _session.ReadModelChanged += Queue;
            ResetView();
            if (_seated) StartCoroutine(Enter());
        }

        private void OnModeChanged(PlayerControlMode mode)
        {
            // Pause preserves both the pose and the elapsed time of the card in flight.
            if (mode == PlayerControlMode.UserInterface)
            {
                controls.gameObject.SetActive(false);
                return;
            }
            bool seated = mode == PlayerControlMode.SeatedAtTable;
            if (seated == _seated)
            {
                if (seated && !_busy && _shown != null) controls.Show(_session, _shown);
                return;
            }
            _seated = seated;
            ResetView();
            if (seated) StartCoroutine(Enter());
            else actor.Play("Idle");
        }

        private void ResetView()
        {
            StopAllCoroutines();
            _busy = false;
            _pending = _shown = null;
            controls.gameObject.SetActive(false);
            actor.HoldOffer(false);
            actor.Express(null);
            cards.Clear();
        }

        private IEnumerator Enter()
        {
            _busy = true;
            actor.Play("Aparicion_Dealer", 1.55f);
            yield return new WaitForSeconds(1.55f);
            if (_session != null)
            {
                _pending = null;
                GameSessionReadModel current = _session.ReadModel;
                cards.Restore(current);
                Show(current);
            }
            _busy = false;
        }

        private void Refresh() => Queue(_session.ReadModel);

        // One command can publish InitialDeal, evaluation and Resolution synchronously.
        // Consume its final public snapshot on the next frame, once per command.
        private void Queue(GameSessionReadModel model)
        {
            if (_seated) _pending = model;
        }

        private void Update()
        {
            if (!_seated || _busy || _pending == null || player.CurrentMode != PlayerControlMode.SeatedAtTable) return;
            var next = _pending;
            _pending = null;
            StartCoroutine(Present(next));
        }

        private IEnumerator Present(GameSessionReadModel next)
        {
            _busy = true;
            controls.gameObject.SetActive(false);
            if (next.PendingDecision?.IsBlindChoice == true && _shown.PendingDecision != null)
            {
                actor.HoldOffer(true, true);
                yield return new WaitForSeconds(0.25f);
                Show(next);
                _busy = false;
                yield break;
            }

            actor.HoldOffer(false);
            int count = next.PlayerCards.Count + next.DealerCards.Count;
            bool opening = _shown.Phase == GamePhase.Betting && next.Phase != GamePhase.Betting;
            if (count == 0) cards.Clear();
            if (opening)
            {
                actor.Play("Inicio_Mano", 1.25f);
                yield return new WaitForSeconds(1.25f);
            }

            if (count > 0) yield return cards.RevealHoleCard(next);
            int added = count - cards.Count;
            if (added > 0)
            {
                bool initial = cards.Count < 6;
                float duration = initial ? Mathf.Max(0.8f, added * 0.32f) : 0.65f * added;
                actor.Play(initial ? "Reparto_Cartas" : "Reparto_otra_carta_mas", duration);
                yield return cards.Deal(next, duration);
            }
            else if (count > 0)
            {
                yield return cards.Deal(next, 0f);
            }

            actor.Express(next);
            if (next.PendingDecision != null && next.PendingDecision != _shown.PendingDecision)
            {
                actor.Play("Aparicion_Carta", 1.1f);
                yield return new WaitForSeconds(0.75f);
                actor.HoldOffer(true);
                yield return new WaitForSeconds(0.35f);
            }
            else if (next.Outcome.HasValue && !_shown.Outcome.HasValue)
            {
                if (next.Outcome == HandOutcome.Loss)
                    actor.Play("Risa_Dealer_pierdeJugador", 1.6f);
                else if (next.Outcome == HandOutcome.NormalWin || next.Outcome == HandOutcome.InitialTwentyThree)
                    actor.Play("Dealer_molesto_jugadorGana", 1.6f);
                else
                    actor.Play("Espera_decision_de_reparto");
                yield return new WaitForSeconds(1.6f);
            }
            else if (next.Phase == GamePhase.Betting && _shown.Phase != GamePhase.Betting)
            {
                actor.Play("Idle");
            }
            Show(next);
            _busy = false;
        }

        private void Show(GameSessionReadModel model)
        {
            actor.Express(model);
            actor.HoldOffer(model.PendingDecision != null, model.PendingDecision?.IsBlindChoice == true);
            if (model.PendingDecision != null) actor.Play("Estatico_aparicion_Carta");
            else if (model.PlayerCards.Count > 0) actor.Play("Espera_decision_de_reparto");

            ScheduleDistortions(model.PlayerCards, _shown?.PlayerCards);
            ScheduleDistortions(model.DealerCards, _shown?.DealerCards);
            _shown = model;
            if (player.CurrentMode == PlayerControlMode.SeatedAtTable) controls.Show(_session, model);
        }

        private void ScheduleDistortions(IReadOnlyList<CardReadModel> row, IReadOnlyList<CardReadModel> previous)
        {
            foreach (var card in row)
            {
                if (!card.DistortionDuration.HasValue || !card.CardId.HasValue) continue;
                if (previous != null && previous.Count > card.Position && previous[card.Position].IsDistorted) continue;
                StartCoroutine(Expire(card.CardId.Value, (float)card.DistortionDuration.Value.TotalSeconds));
            }
        }

        private IEnumerator Expire(CardId id, float delay)
        {
            yield return new WaitForSeconds(delay);
            _session.TryExpireTimedCardDistortion(id);
        }
    }
}
