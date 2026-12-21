using System.Collections;
using System.Collections.Generic;
using TwentyThree.Application.Gameplay;
using UnityEngine;

namespace TwentyThree.Presentation.Dealer
{
    public sealed class DealerCards : MonoBehaviour
    {
        [SerializeField] private MeshRenderer cardTemplate;
        [SerializeField] private Transform dealOrigin;

        private const int Back = 52;
        private static readonly int Face = Shader.PropertyToID("_Face");
        private static readonly int Flicker = Shader.PropertyToID("_Flicker");
        private readonly List<MeshRenderer> _player = new();
        private readonly List<MeshRenderer> _dealer = new();
        private MaterialPropertyBlock _ink;

        public int Count => _player.Count + _dealer.Count;

        public void Clear()
        {
            foreach (MeshRenderer card in _player) Destroy(card.gameObject);
            foreach (MeshRenderer card in _dealer) Destroy(card.gameObject);
            _player.Clear();
            _dealer.Clear();
        }

        public IEnumerator RevealHoleCard(GameSessionReadModel model)
        {
            if (_dealer.Count < 3 || model.DealerCards.Count < 3 || model.DealerCards[2].IsHidden || !IsBack(_dealer[2]))
                yield break;

            Transform hole = _dealer[2].transform;
            Quaternion rotation = hole.localRotation;
            Vector3 start = hole.localPosition;
            Print(_dealer[2], model.DealerCards[2]);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.4f)
            {
                hole.localRotation = rotation * Quaternion.Euler(0, 180f * (1 - Mathf.SmoothStep(0, 1, t)), 0);
                hole.localPosition = start + Vector3.up * (0.53f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            hole.SetLocalPositionAndRotation(start, rotation);
        }

        public IEnumerator Deal(GameSessionReadModel model, float duration)
        {
            int oldPlayer = _player.Count;
            int oldDealer = _dealer.Count;
            int added = model.PlayerCards.Count + model.DealerCards.Count - Count;
            if (added <= 0)
            {
                UpdateRow(_player, model.PlayerCards);
                UpdateRow(_dealer, model.DealerCards);
                yield break;
            }
            var slides = new List<(Transform card, Vector3 start, Vector3 end)>();
            for (int i = 0; i < oldPlayer; i++) Remember(_player[i].transform, i, model.PlayerCards.Count);
            for (int i = 0; i < oldDealer; i++) Remember(_dealer[i].transform, i, model.DealerCards.Count);
            UpdateRow(_player, model.PlayerCards);
            UpdateRow(_dealer, model.DealerCards);

            // Deal alternately, even if a decision interrupted a pair halfway through.
            float flight = Mathf.Min(0.4f, duration);
            float windup = Mathf.Min(duration * 0.22f, duration - flight);
            float interval = added > 1 ? (duration - flight - windup) / (added - 1) : 0f;
            var flights = new List<(Transform card, Vector3 target, Quaternion rotation)>();
            for (int i = 0; i < Mathf.Max(_player.Count, _dealer.Count); i++)
            {
                if (i >= oldPlayer && i < _player.Count) AddFlight(_player[i]);
                if (i >= oldDealer && i < _dealer.Count) AddFlight(_dealer[i]);
            }

            var starts = new Vector3[added];
            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                foreach (var (card, start, end) in slides)
                    card.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, time / 0.22f));

                for (int i = 0; i < flights.Count; i++)
                {
                    var (card, target, rotation) = flights[i];
                    float t = Mathf.Clamp01((time - windup - interval * i) / flight);
                    if (t <= 0f) continue;
                    if (!card.gameObject.activeSelf)
                    {
                        starts[i] = transform.InverseTransformPoint(dealOrigin.TransformPoint(0, 0.006f, 0));
                        card.gameObject.SetActive(true);
                    }
                    float arc = Mathf.Sin(t * Mathf.PI);
                    card.localPosition = Vector3.Lerp(starts[i], target, t) + Vector3.up * (arc * 0.35f);
                    card.localRotation = rotation * Quaternion.Euler(0, 180f * (1f - t), arc * 12f);
                }
                yield return null;
            }
            foreach (var slide in slides) slide.card.localPosition = slide.end;
            foreach (var (card, target, rotation) in flights)
            {
                card.gameObject.SetActive(true);
                card.SetLocalPositionAndRotation(target, rotation);
            }

            void Remember(Transform card, int index, int size)
            {
                var end = card.localPosition;
                end.x = SlotX(index, size);
                slides.Add((card, card.localPosition, end));
            }

            void AddFlight(MeshRenderer renderer)
            {
                Transform card = renderer.transform;
                flights.Add((card, card.localPosition, card.localRotation));
                card.gameObject.SetActive(false);
            }
        }

        public void Restore(GameSessionReadModel model)
        {
            Clear();
            UpdateRow(_player, model.PlayerCards);
            UpdateRow(_dealer, model.DealerCards);
        }

        private void UpdateRow(List<MeshRenderer> row, IReadOnlyList<CardReadModel> cards)
        {
            bool player = row == _player;
            for (int i = 0; i < cards.Count; i++)
            {
                if (i >= row.Count)
                {
                    MeshRenderer copy = Instantiate(cardTemplate, transform);
                    _ink ??= new MaterialPropertyBlock();
                    _ink.SetFloat("_FeltHeight", transform.position.y);
                    copy.transform.GetChild(0).GetComponent<MeshRenderer>().SetPropertyBlock(_ink);
                    copy.name = (player ? "P" : "D") + (i + 1);
                    copy.gameObject.SetActive(true);
                    row.Add(copy);
                }
                float tilt = player ? 6f : 20f;
                float lift = 0.76f * Mathf.Sin(tilt * Mathf.Deg2Rad);
                row[i].transform.SetLocalPositionAndRotation(
                    new Vector3(SlotX(i, cards.Count), lift + 0.025f + 0.009f * i, player ? 1.24f : -0.8f),
                    Quaternion.Euler(90f - tilt, 180, 0));
                Print(row[i], cards[i]);
            }
        }

        private static float SlotX(int index, int count)
        {
            float gap = Mathf.Min(1.22f, 4.9f / Mathf.Max(1, count - 1));
            return ((count - 1) * 0.5f - index) * gap;
        }

        private bool IsBack(MeshRenderer card)
        {
            card.GetPropertyBlock(_ink);
            return _ink.GetFloat(Face) == Back;
        }

        private void Print(MeshRenderer card, CardReadModel model)
        {
            int face = Back;
            if (!model.IsHidden && model.Rank.HasValue && model.Suit.HasValue)
            {
                int suit = (int)model.Suit.Value;
                bool changed = model.HasMechanicalOverride && !model.IsDistorted;
                int rank = changed ? model.DisplayedValue.Value : (int)model.Rank.Value;
                // A fixed one from EV-02 cannot be scored as an ace. Its four
                // suit variants follow the back in the atlas.
                face = changed && rank == 1 ? Back + 1 + suit : suit * 13 + rank - 1;
            }
            _ink ??= new MaterialPropertyBlock();
            _ink.SetFloat(Face, face);
            _ink.SetFloat(Flicker, model.DistortionDuration.HasValue
                ? (model.DistortionDuration.Value.TotalSeconds < 1 ? 1f : 0.35f) : 0f);
            card.SetPropertyBlock(_ink);
        }
    }
}
