using TwentyThree.Presentation.Player;
using UnityEngine;

namespace TwentyThree.Presentation.Dealer
{
    [RequireComponent(typeof(Light))]
    public sealed class DealerRoomFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerModeController player;
        [SerializeField] private Animator dealer;
        [SerializeField] private Transform dealingHand;
        [SerializeField] private Light signGlow;
        [SerializeField] private Transform rightChips;
        [SerializeField] private Transform leftChips;

        private Light _spot;
        private float _tableIntensity;
        private float _signIntensity;
        private Quaternion _restRotation;
        private Vector3 _rightRest;
        private Vector3 _leftRest;

        private void OnEnable()
        {
            _spot = GetComponent<Light>();
            _tableIntensity = _spot.intensity;
            _signIntensity = signGlow.intensity;
            _restRotation = transform.localRotation;
            _rightRest = rightChips.localPosition;
            _leftRest = leftChips.localPosition;
            player.ModeChanged += OnModeChanged;
        }

        private void OnDisable()
        {
            if (player != null) player.ModeChanged -= OnModeChanged;
            RestoreRoom();
        }

        private void OnModeChanged(PlayerControlMode mode)
        {
            if (mode == PlayerControlMode.Exploration) RestoreRoom();
        }

        private void RestoreRoom()
        {
            transform.localRotation = _restRotation;
            if (_spot != null) _spot.intensity = _tableIntensity;
            if (signGlow != null) signGlow.intensity = _signIntensity;
            if (rightChips != null) rightChips.localPosition = _rightRest;
            if (leftChips != null) leftChips.localPosition = _leftRest;
        }

        private void LateUpdate()
        {
            if (player.CurrentMode != PlayerControlMode.SeatedAtTable || Time.deltaTime <= 0f) return;

            // Read the pose after the Animator updates, including sped-up and interrupted deals.
            var state = dealer.IsInTransition(0)
                ? dealer.GetNextAnimatorStateInfo(0) : dealer.GetCurrentAnimatorStateInfo(0);
            float t = state.normalizedTime;
            float table = 1f;
            float sign = 1f;
            float swing = 0f;
            float impact = 0f;

            if (state.IsName("Aparicion_Dealer"))
            {
                float approach = Pulse(t, 0.38f, 0.38f);
                table -= 0.12f * approach;
                sign += 0.48f * approach;
                table += 0.09f * Pulse(t, 0.88f, 0.14f);
            }
            else if (state.IsName("Inicio_Mano") || state.IsName("Reparto_Cartas") ||
                     state.IsName("Reparto_otra_carta_mas"))
            {
                float reach = dealingHand.position.x - dealer.transform.position.x;
                swing = Mathf.Clamp(reach * 4.5f, -6f, 6f);
                table += 0.08f * Mathf.Clamp01(1f - Mathf.Abs(reach));
            }
            else if (state.IsName("Aparicion_Carta") || state.IsName("Estatico_aparicion_Carta"))
            {
                float offer = state.loop ? 1f : Mathf.SmoothStep(0f, 1f, t / 0.7f);
                table -= 0.13f * offer;
                sign += 0.35f * offer;
            }
            else if (state.IsName("Risa_Dealer_pierdeJugador"))
            {
                // Three upward beats of the mask, at frames 600, 610 and 620 of the FBX.
                float laugh = Pulse(t, 25f / 60f, 0.09f) + Pulse(t, 35f / 60f, 0.09f)
                    + Pulse(t, 45f / 60f, 0.09f);
                sign += 0.54f * laugh;
                table -= 0.07f * laugh;
            }
            else if (state.IsName("Dealer_molesto_jugadorGana"))
            {
                // The raised hand drops at frame 705 of 640-730. The nearer stack reacts first.
                impact = t - 65f / 90f;
                float strike = Pulse(impact, 0.035f, 0.075f);
                table += 0.19f * strike - 0.1f * Pulse(t, 0.58f, 0.16f);
                sign -= 0.33f * strike;
            }

            float ease = 1f - Mathf.Exp(-Time.deltaTime * 14f);
            _spot.intensity = Mathf.Lerp(_spot.intensity, _tableIntensity * table, ease);
            signGlow.intensity = Mathf.Lerp(signGlow.intensity, _signIntensity * sign, ease);
            var aim = _restRotation * Quaternion.Euler(0f, swing, 0f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, aim, ease);
            rightChips.localPosition = _rightRest + Vector3.up * (0.07f * Bounce(impact));
            leftChips.localPosition = _leftRest + Vector3.up * (0.045f * Bounce(impact - 0.025f));
        }

        private static float Pulse(float time, float peak, float radius) =>
            Mathf.SmoothStep(1f, 0f, Mathf.Abs(time - peak) / radius);

        private static float Bounce(float time)
        {
            float t = Mathf.Clamp01(time / 0.12f);
            return 4f * t * (1f - t);
        }
    }
}
