using System.Collections.Generic;
using TwentyThree.Application.Gameplay;
using TwentyThree.Domain.Gameplay;
using TwentyThree.Domain.Psychology;
using UnityEngine;

namespace TwentyThree.Presentation.Dealer
{
    [ExecuteAlways]
    public sealed class DealerActor : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer model;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private Transform offerCard;
        [SerializeField] private Transform secondCard;

        private readonly Dictionary<string, float> _lengths = new();
        private MaterialPropertyBlock _properties;
        private Color _ink;
        private Color _glove;
        private Color _target;
        private float _frown;
        private float _grin;
        private float _spread;
        private float _time;
        private HandOutcome? _reaction;

        private static readonly Color Ivory = new(1f, 0.91f, 0.76f);
        private static readonly Color Phosphor = new(0.42f, 1f, 0.75f);
        private static readonly Color Blue = new(0.38f, 0.8f, 1f);
        private static readonly Color Violet = new(0.86f, 0.49f, 1f);
        private static readonly Color Crimson = new(1f, 0.29f, 0.15f);

        private void OnEnable()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                _lengths[clip.name] = clip.length;
            }
            _properties = new MaterialPropertyBlock();
            _target = _glove = Ivory;
            _ink = Phosphor;
        }

        public void Play(string motion, float seconds = 0f)
        {
            if (!_lengths.TryGetValue(motion, out float length))
            {
                Debug.LogWarning($"Missing dealer animation {motion}.", this);
                return;
            }
            animator.speed = seconds > 0 ? length / seconds : 1f;
            animator.CrossFadeInFixedTime(motion, 0.14f * animator.speed, 0, 0f);
        }

        public void Express(GameSessionReadModel model)
        {
            _reaction = model?.Outcome;
            _target = _reaction switch
            {
                HandOutcome.Loss => Crimson,
                HandOutcome.NormalWin or HandOutcome.InitialTwentyThree => Blue,
                _ when model?.PressureBand >= PressureBand.Crisis => Crimson,
                _ when model?.PendingDecision != null || model?.PressureBand >= PressureBand.Tension => Violet,
                _ => Ivory
            };
        }

        public void HoldOffer(bool showing, bool pair = false)
        {
            offerCard.gameObject.SetActive(showing);
            secondCard.gameObject.SetActive(showing && pair);
            if (!showing) _spread = 0f;
        }

        private void LateUpdate()
        {
            if (_properties == null || model == null) return;
            _time += Time.deltaTime;
            float ease = 1 - Mathf.Exp(-Time.deltaTime * 6f);
            _glove = Color.Lerp(_glove, _target, ease);
            _ink = Color.Lerp(_ink, _target == Ivory ? Phosphor : _target, ease);
            _frown = Mathf.Lerp(_frown, _target == Blue ? 1 : 0, ease);
            _grin = Mathf.Lerp(_grin, _reaction == HandOutcome.Loss ? 1 : 0, ease);
            float blink = Mathf.Clamp01(Mathf.Abs(_time % 4.7f - 3.8f) * 10f);
            float gaze = 0.15f * (float)System.Math.Tanh(3f * Mathf.Sin(_time * 1.21f));

            if (offerCard.gameObject.activeSelf)
            {
                Vector3 center = (leftHand.position + rightHand.position) * 0.5f
                    + Vector3.forward * 0.56f + Vector3.up * (0.055f * Mathf.Sin(_time * 3.1f));
                _spread = Mathf.MoveTowards(_spread, secondCard.gameObject.activeSelf ? 1 : 0, Time.deltaTime * 4);
                float tilt = Mathf.Sin(_time * 2f) * 4f;
                offerCard.position = center + Vector3.right * (0.27f * _spread);
                offerCard.localRotation = Quaternion.Euler(8f, 180f, tilt + 13f * _spread);
                secondCard.position = center - Vector3.right * (0.27f * _spread) + Vector3.forward * 0.04f;
                secondCard.localRotation = Quaternion.Euler(8f, 180f, tilt - 13f * _spread);
            }

            _properties.SetMatrix("_Head", head.worldToLocalMatrix);
            _properties.SetMatrix("_Left", leftHand.worldToLocalMatrix);
            _properties.SetMatrix("_Right", rightHand.worldToLocalMatrix);
            _properties.SetColor("_Glove", _glove);
            _properties.SetColor("_Ember", _ink);
            _properties.SetVector("_Expression", new Vector4(blink, gaze, _frown, _grin));
            model.SetPropertyBlock(_properties);
        }
    }
}
