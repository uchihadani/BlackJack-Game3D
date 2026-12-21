using System;
using TMPro;
using TwentyThree.Application.Gameplay;
using TwentyThree.Domain.Economy;
using TwentyThree.Domain.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TwentyThree.Presentation.Dealer
{
    public sealed class DealerControls : MonoBehaviour
    {
        [SerializeField] private TMP_Text funds;
        [SerializeField] private TMP_Text debt;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text round;
        [SerializeField] private TMP_Text score;
        [SerializeField] private Button[] buttons;

        private IGameSession _session;
        private Money _stake;
        private int _count;

        public event Action CommandCompleted;

        public void Show(IGameSession session, GameSessionReadModel model)
        {
            if (_session != session)
            {
                _session = session;
                _stake = session.Rules.MinimumBet;
            }

            gameObject.SetActive(true);
            funds.text = Format(model.AvailableMoney);
            debt.text = Format(model.RemainingDebt);
            int hand = session.CurrentHandNumber - (model.Phase == GamePhase.PostHand ? 1 : 0);
            round.text = $"RONDA  {session.CurrentRoundNumber}     /     MANO  {hand}";
            score.transform.parent.gameObject.SetActive(model.PlayerCards.Count > 0);
            score.text = $"VOS   {Total(model.VisiblePlayerTotal)}      /      DEALER   {Total(model.VisibleDealerTotal)}";

            _count = 0;
            foreach (Button button in buttons)
            {
                button.onClick.RemoveAllListeners();
                button.gameObject.SetActive(false);
            }

            if (model.PendingDecision != null)
            {
                Offer(model.PendingDecision);
            }
            else
            {
                switch (model.Phase)
                {
                    case GamePhase.Betting:
                        Betting(model);
                        break;
                    case GamePhase.PlayerTurn:
                        status.text = session.CurrentVoicesMessage is VoicesMessage voice
                            ? $"Voces   /   El Dealer {(voice.DealerHasTwentyThreeMessage ? "tiene" : "no tiene")} 23{(voice.SuspicionSignal ? "  ¿...?" : "")}"
                            : $"Apuesta   {Format(model.LockedBet)}     /     Límite   23";
                        Add("Pedir", session.TryHit);
                        Add("Plantarse", session.TryStand);
                        break;
                    case GamePhase.RoundSettlement:
                    case GamePhase.PostHand:
                    case GamePhase.FundingRequired:
                        Settlement(model);
                        break;
                    case GamePhase.DemoCompleted:
                        status.text = "Deuda saldada";
                        break;
                    case GamePhase.DebtDeadlineMissed:
                        status.text = "Se agotó el plazo";
                        break;
                }
            }

            if (_count > 0 && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                buttons[0].Select();
            }
        }

        private void Betting(GameSessionReadModel model)
        {
            Money min = _session.Rules.MinimumBet;
            Money max = model.AvailableMoney < _session.CurrentMaximumBet
                ? model.AvailableMoney : _session.CurrentMaximumBet;
            if (_stake > max) _stake = max;
            status.text = $"Apuesta   {Format(_stake)}     /     Máximo   {Format(max)}";
            Add("Repartir", () => _session.TryConfirmBet(_stake));
            if (_stake > min) Adjust("Bajar", _stake - min < min ? min : _stake - min);
            if (_stake < max) Adjust("Subir", _stake + min > max ? max : _stake + min);
            Add("Todo", _session.TryConfirmAllIn);
        }

        private void Adjust(string label, Money next)
        {
            Add(label, () =>
            {
                _stake = next;
                return GameCommandResult.Success();
            });
        }

        private void Offer(PendingContentDecision offer)
        {
            string detail = offer.DescriptionHidden ? "" : offer.TechnicalCode switch
            {
                "SC-01" => "Barajar el resto del mazo",
                "SC-02" => "Bloquear objetos por esta ronda",
                "SC-03" => "Ocultar las cartas hasta el final",
                "SC-04" => "Elegir a ciegas entre dos cartas",
                "SC-05" => $"Duplicar fondos a cambio de un ojo. Lucidez máxima {_session.Rules.PhaseThree.SurrenderedEyeLucidityMaximum}",
                "EV-01" => "Oír un rumor sobre el Dealer",
                "EV-03" => "Ocultar tu tercera carta a cambio de un bono",
                _ => ""
            };
            status.text = string.IsNullOrEmpty(detail) ? offer.DisplayName : $"{offer.DisplayName}   /   {detail}";
            if (offer.IsBlindChoice)
            {
                Decide("Carta A", ContentDecisionOption.ChoiceA);
                Decide("Carta B", ContentDecisionOption.ChoiceB);
            }
            else if (_session.Phase == GamePhase.ItemDecision)
            {
                Decide("Confirmar", ContentDecisionOption.Confirm);
                Decide("Cancelar", ContentDecisionOption.Cancel);
            }
            else
            {
                if (offer.CanAccept) Decide("Aceptar", ContentDecisionOption.Accept);
                if (offer.CanReject)
                {
                    string cost = offer.RejectionCost > _session.AvailableMoney
                        ? "Presión" : Format(offer.RejectionCost);
                    Decide($"Rechazar · {cost}", ContentDecisionOption.Reject);
                }
            }
        }

        private void Decide(string label, ContentDecisionOption choice)
        {
            Add(label, () => _session.TryResolveContentDecision(choice));
        }

        private void Settlement(GameSessionReadModel model)
        {
            status.text = model.Outcome switch
            {
                HandOutcome.Loss => "Perdiste",
                HandOutcome.NormalWin => "Ganaste",
                HandOutcome.InitialTwentyThree => "23 inicial",
                HandOutcome.ProtectedDraw => "Empate protegido",
                HandOutcome.TechnicalDraw => "Empate técnico",
                HandOutcome.Draw => "Empate",
                _ => "Sin fondos para apostar"
            };

            if (model.Phase == GamePhase.PostHand && _session.CanAffordMinimumBet)
            {
                Add("Otra mano", _session.TryContinue);
            }
            else
            {
                status.text += $"     /     Interés al cerrar   {_session.Rules.InterestPerRound.Value / 100m:0.##}%";
                if (model.Phase == GamePhase.RoundSettlement) Add("Cerrar ronda", _session.TryCloseRound);
                else Add("Abandonar ronda", _session.TryAbandonRound);
            }

            if (model.Phase != GamePhase.FundingRequired && model.AvailableMoney >= model.RemainingDebt)
            {
                Add("Saldar deuda", () => _session.TryPayDebt(model.RemainingDebt));
            }
        }

        private void Add(string label, Func<GameCommandResult> command)
        {
            Button button = buttons[_count++];
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TMP_Text>().text = label;
            button.onClick.AddListener(() =>
            {
                if (!isActiveAndEnabled) return;
                if (command().Succeeded)
                {
                    gameObject.SetActive(false);
                    CommandCompleted?.Invoke();
                }
                else
                {
                    status.text = "Acción no disponible";
                }
            });
        }

        private static string Format(Money money) => (money.MinorUnits / 100m).ToString("0.##");
        private static string Total(int? value) => value?.ToString() ?? "?";
    }
}
