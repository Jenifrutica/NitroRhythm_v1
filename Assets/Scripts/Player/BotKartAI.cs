using UnityEngine;

namespace NitroRhythm.Player
{
    /// <summary>
    /// Simple bot AI that drives a PlayerKartController (scheme Bot):
    /// races forward, steers back toward the track center, and jumps over
    /// gaps / obstacles detected ahead.
    /// </summary>
    public class BotKartAI : MonoBehaviour
    {
        [Header("Driving")]
        [SerializeField] private float _centerSteering = 0.4f;
        [SerializeField] private float _jumpCooldown = 0.25f;
        [SerializeField] private float _obstacleLookAhead = 8f;
        [SerializeField] private float _gapCheckDepth = 3f;
        [SerializeField] private float _gapProbeSeconds = 0.16f;

        private PlayerKartController _kart;
        private float _lastJumpTime;

        private void Awake()
        {
            _kart = GetComponent<PlayerKartController>();
        }

        private void Update()
        {
            if (_kart == null)
            {
                _kart = GetComponent<PlayerKartController>();
                return;
            }

            switch (_kart.Mode)
            {
                case PlayerKartController.MoveMode.Hop:
                {
                    // Slide sideways under the tile the hop is aimed at (steer right = -z).
                    float targetZ = NitroRhythm.World.HopTile.Targets.TryGetValue(_kart, out Vector3 t) ? t.z : 0f;
                    _kart.SetDriveInput(1f, Mathf.Clamp((transform.position.z - targetZ) * 0.9f, -1f, 1f));
                    return;
                }
                case PlayerKartController.MoveMode.Flight:
                {
                    NitroRhythm.World.FlightRing ring = NitroRhythm.World.FlightRing.NextAhead(transform.position.x);
                    Vector3 aim = ring != null ? ring.transform.position : transform.position + Vector3.right * 20f;
                    _kart.SetDriveInput(Mathf.Clamp((aim.y - transform.position.y) * 0.5f, -1f, 1f), SteerToward(aim));
                    return;
                }
            }

            // Always throttle forward; aim at a point ahead on the centre line.
            float vertical = 1f;
            float horizontal = SteerToward(new Vector3(transform.position.x + 12f, transform.position.y, 0f));

            if (_kart.IsGrounded && Time.time - _lastJumpTime > _jumpCooldown && IsObstacleAhead())
            {
                _kart.RequestJump();
                _lastJumpTime = Time.time;
            }

            _kart.SetDriveInput(vertical, horizontal);
        }

        private float SteerToward(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (to.sqrMagnitude < 0.01f || forward.sqrMagnitude < 0.01f) return 0f;
            return Mathf.Clamp(Vector3.SignedAngle(forward, to, Vector3.up) / 25f, -1f, 1f);
        }

        private bool IsObstacleAhead()
        {
            Vector3 origin = transform.position + Vector3.up * 0.2f;

            // Probe the ground AHEAD of the kart (distance grows with speed, so the
            // jump starts right at the edge instead of after already falling).
            float probeDistance = Mathf.Clamp(Mathf.Abs(_kart.CurrentSpeed) * _gapProbeSeconds, 2.5f, 12f);
            Vector3 edge = origin + transform.forward * probeDistance;
            if (!Physics.Raycast(edge, Vector3.down, _gapCheckDepth, ~0, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            // Beat traps (spikes, sound walls, drum waves) ahead and armed — jump them.
            foreach (RaycastHit hit in Physics.RaycastAll(origin, transform.forward, 7f, ~0, QueryTriggerInteraction.Collide))
            {
                NitroRhythm.World.RhythmHazard hazard = hit.collider.GetComponentInParent<NitroRhythm.World.RhythmHazard>();
                if (hazard != null && hazard.Armed) return true;
            }

            // A wall / spinning bar / other obstacle ahead — jump over it.
            if (Physics.Raycast(origin, transform.forward, _obstacleLookAhead, ~0, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            return false;
        }
    }
}
