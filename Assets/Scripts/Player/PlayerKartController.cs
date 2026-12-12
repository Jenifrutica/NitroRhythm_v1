using UnityEngine;
using NitroRhythm.Combat;
using NitroRhythm.Controls;

namespace NitroRhythm.Player
{
    /// <summary>
    /// Snappy arcade kart controller for the NitroRhythm Speedrun Obby.
    /// High-velocity movement (moveSpeed 35 / acceleration 60 / turnSpeed 160),
    /// Space-jump with a sphere ground check, custom gravity, continuous
    /// collision detection and speed-boost / debuff hooks.
    /// </summary>
    public class PlayerKartController : MonoBehaviour, IDamageable, ITargetSelectable
    {
        /// <summary>Which binding set the kart uses (P1: WASD/Space, P2: Arrows/Right Shift, P3: IJKL/Enter, Bot: AI-driven).</summary>
        public enum InputScheme
        {
            PlayerOne,
            PlayerTwo,
            PlayerThree,
            Bot
        }

        [Header("Arcade Kart Tuning")]
        [SerializeField] private InputScheme _inputScheme = InputScheme.PlayerOne;
        [SerializeField] private float _moveSpeed = 35f;    // high-velocity speedrun feel
        [SerializeField] private float _turnSpeed = 160f;   // degrees per second
        [SerializeField] private float _acceleration = 60f; // snappy responsiveness
        [SerializeField] private float _gravity = -25f;     // custom gravity for snappy falls
        [SerializeField] private float _groundDrag = 4f;
        [SerializeField] private float _airDrag = 0.5f;

        [Header("Jump")]
        [SerializeField] private float _jumpForce = 12f;    // upward velocity applied on Space

        [Header("Ground Check")]
        [SerializeField] private float _groundCheckRadius = 0.4f;
        [SerializeField] private float _groundCheckDistance = 0.85f;
        [SerializeField] private LayerMask _groundMask = ~0;

        [Header("Kart Scale")]
        [SerializeField] private Vector3 _kartScale = new Vector3(2.2f, 1.2f, 3.8f);

        [Header("Air moves")]
        [SerializeField] private int _airJumps = 1;          // double jump
        [SerializeField] private float _glideGravityScale = 0.22f;
        [SerializeField] private float _glideMaxFallSpeed = 3.5f;
        [SerializeField] private float _flightClimbSpeed = 9f;
        [SerializeField] private float _hopLateralSpeed = 11f;

        /// <summary>Drive = normal racing; Hop = bouncing tile to tile on the beat; Flight = flying through rings.</summary>
        public enum MoveMode { Drive, Hop, Flight }

        public MoveMode Mode { get; private set; } = MoveMode.Drive;
        public bool IsGliding { get; private set; }
        public bool IsFlying => Mode == MoveMode.Flight;
        public float FlightTimeLeft => _flightTimer;

        /// <summary>Raised on every jump: true for the mid-air (double) jump.</summary>
        public event System.Action<bool> Jumped;

        private int _airJumpsLeft;
        private float _flightTimer;
        private float _flightSpeed;
        private float _flightCeiling;
        private float _hopGraceTimer;

        private Rigidbody _rb;
        private bool _isGrounded;
        private float _boostTimer;
        private float _boostMultiplier = 1f;

        private IInputProvider _input;
        private KeyboardInputProvider _keyboard;
        private ScriptedInputProvider _scripted;
        private InputScheme _providerScheme;

        /// <summary>Temporary speed modifier (debuffs &lt; 1, boosts &gt; 1). Applied to target speed.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>True while the kart is K.O. waiting to revive: no steering, throttle or jumping.</summary>
        public bool ControlLocked { get; set; }

        /// <summary>True when the kart is resting on a solid surface (track/platform).</summary>
        public bool IsGrounded => _isGrounded;

        /// <summary>Which input scheme this kart uses (P1: WASD/Space, P2: Arrows/Right Shift).</summary>
        public InputScheme Scheme => _inputScheme;

        /// <summary>Assigns the input scheme at runtime (used by split-screen setup).</summary>
        public void SetInputScheme(InputScheme scheme)
        {
            _inputScheme = scheme;
            _input = null; // rebuilt lazily for the new scheme
        }

        /// <summary>Injects a custom input source (bot AI, replay, network).</summary>
        public void SetInputProvider(IInputProvider provider)
        {
            _input = provider;
        }

        /// <summary>External drive input for bot-controlled karts (InputScheme.Bot).</summary>
        public void SetDriveInput(float vertical, float horizontal)
        {
            EnsureInputProvider();
            _scripted?.SetDrive(vertical, horizontal);
        }

        /// <summary>Holds the jump button for bot-controlled karts (glide / climb while flying).</summary>
        public void SetJumpHeld(bool held)
        {
            EnsureInputProvider();
            if (_scripted != null) _scripted.JumpHeld = held;
        }

        /// <summary>Queues a jump for bot-controlled karts.</summary>
        public void RequestJump()
        {
            EnsureInputProvider();
            _scripted?.RequestJump();
        }

        /// <summary>Queues a fire action (villain shooting).</summary>
        public void RequestFire()
        {
            EnsureInputProvider();
            _scripted?.RequestFire();
        }

        /// <summary>Returns true once per fire press for this kart's input source.</summary>
        public bool ConsumeFireInput()
        {
            EnsureInputProvider();
            return _input != null && _input.ConsumeFire();
        }

        private void EnsureInputProvider()
        {
            if (_inputScheme == InputScheme.Bot)
            {
                if (_scripted == null) _scripted = new ScriptedInputProvider();
                _input = _scripted;
                return;
            }

            if (_input == null || _providerScheme != _inputScheme)
            {
                _keyboard = new KeyboardInputProvider(_inputScheme);
                _input = _keyboard;
                _providerScheme = _inputScheme;
            }
        }

        /// <summary>The kart's current forward speed in units/sec.</summary>
        public float CurrentSpeed { get; private set; }

        /// <summary>True while a speed pad / rhythm boost is active (HUD + engine sound).</summary>
        public bool IsBoosting => _boostTimer > 0f;
        public float BoostTimeLeft => _boostTimer;
        public float BoostMultiplier => _boostMultiplier;

        private void Awake()
        {
            // Standard vehicle proportions for the speedrun karts.
            transform.localScale = _kartScale;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody>();
            }

            _rb.mass = 50f;
            _rb.useGravity = false; // custom gravity for snappy arcade falls
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void Update()
        {
            EnsureInputProvider();

            // Keyboard edge triggers are polled once per frame; physics reads
            // the latched values in FixedUpdate through the provider.
            if (_keyboard != null && _inputScheme != InputScheme.Bot)
            {
                _keyboard.Poll();
            }

            if (_boostTimer > 0f)
            {
                _boostTimer -= Time.deltaTime;
                if (_boostTimer < 0f)
                {
                    _boostTimer = 0f;
                    _boostMultiplier = 1f;
                }
            }
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            if (_isGrounded) _airJumpsLeft = _airJumps;
            ApplyGravity();
            if (ControlLocked)
            {
                _input?.ConsumeJump();   // discard presses made while down
                _rb.linearDamping = 6f;   // coast to a stop
                CurrentSpeed = 0f;
                if (Mode != MoveMode.Drive) EndSpecialMode();
                return;
            }

            switch (Mode)
            {
                case MoveMode.Hop:
                    UpdateHop();
                    return;
                case MoveMode.Flight:
                    UpdateFlight();
                    return;
            }

            ApplySteering();
            ApplyDrive();
            ApplyJump();
        }

        // ------------------------------------------------------------ hop (tiles on the beat)

        /// <summary>
        /// Launches the kart on a ballistic hop that lands on <paramref name="target"/> after exactly
        /// <paramref name="seconds"/> (the next beat). While hopping the kart faces down the track and the
        /// steering moves it sideways: landing on the next tile is the player's job.
        /// </summary>
        public void BeginHop(Vector3 target, float seconds)
        {
            if (_rb == null || ControlLocked) return;
            seconds = Mathf.Max(0.18f, seconds);
            Mode = MoveMode.Hop;
            IsGliding = false;
            _hopGraceTimer = 0.15f;
            // The target is a surface: aim the kart's underside at it, not its pivot.
            target.y += FootOffset() + 0.3f;   // a little clearance: touch down just before the centre
            float vx = (target.x - transform.position.x) / seconds;
            float vy = (target.y - transform.position.y) / seconds - 0.5f * _gravity * seconds;
            _rb.linearVelocity = new Vector3(vx, vy, _rb.linearVelocity.z * 0.5f);
            transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            CurrentSpeed = vx;
        }

        /// <summary>Height from the kart's lowest collider point to its pivot.</summary>
        public float FootOffset()
        {
            float bottom = float.MaxValue;
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                bottom = Mathf.Min(bottom, c.bounds.min.y);
            }
            return bottom == float.MaxValue ? 0f : Mathf.Max(0f, transform.position.y - bottom);
        }

        private void UpdateHop()
        {
            _input?.ConsumeJump();   // the hop is automatic: the beat jumps for you
            float steer = _input != null ? _input.Steer : 0f;
            Vector3 v = _rb.linearVelocity;
            v.z = Mathf.MoveTowards(v.z, -steer * _hopLateralSpeed, 60f * Time.fixedDeltaTime);
            _rb.linearVelocity = v;
            _rb.linearDamping = 0f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, 90f - steer * 12f, 0f), 240f * Time.fixedDeltaTime);
            CurrentSpeed = v.x;

            _hopGraceTimer -= Time.fixedDeltaTime;
            // Landing on regular ground (not a tile, which re-launches the hop itself) ends the hop run.
            if (_hopGraceTimer <= 0f && _isGrounded && v.y <= 0.1f && !StandingOnHopTile())
            {
                EndSpecialMode();
            }
        }

        private bool StandingOnHopTile()
        {
            return Physics.SphereCast(transform.position + Vector3.up * 0.1f, _groundCheckRadius, Vector3.down, out RaycastHit hit,
                       _groundCheckDistance + 0.2f, _groundMask, QueryTriggerInteraction.Ignore)
                   && hit.collider.GetComponentInParent<NitroRhythm.World.HopTile>() != null;
        }

        // ------------------------------------------------------------------- flight

        /// <summary>Takes off: no gravity for <paramref name="seconds"/>; W/S (or holding jump) climb and dive.</summary>
        public void BeginFlight(float seconds, float speed, float ceiling)
        {
            if (_rb == null || ControlLocked) return;
            Mode = MoveMode.Flight;
            IsGliding = false;
            _flightTimer = seconds;
            _flightSpeed = Mathf.Max(speed, 20f);
            _flightCeiling = ceiling;
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 10f, _rb.linearVelocity.z);
            Jumped?.Invoke(true);
        }

        private void UpdateFlight()
        {
            _input?.ConsumeJump();
            _flightTimer -= Time.fixedDeltaTime;
            float steer = _input != null ? _input.Steer : 0f;
            float climb = _input != null ? Mathf.Clamp(_input.Throttle + (_input.JumpHeld ? 1f : 0f), -1f, 1f) : 0f;

            // Steering banks the kart around the track direction; it always flies forward.
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(0f, transform.eulerAngles.y) + steer * 60f * Time.fixedDeltaTime, 50f, 130f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Vector3 forward = transform.forward;
            Vector3 v = forward * _flightSpeed;
            float targetVy = climb * _flightClimbSpeed - 1.2f;
            if (transform.position.y > _flightCeiling && targetVy > 0f) targetVy = 0f;
            v.y = Mathf.MoveTowards(_rb.linearVelocity.y, targetVy, 30f * Time.fixedDeltaTime);
            _rb.linearVelocity = v;
            _rb.linearDamping = 0f;
            CurrentSpeed = _flightSpeed;

            if (_flightTimer <= 0f || (_isGrounded && _flightTimer < 0.6f)) EndSpecialMode();
        }

        public void EndSpecialMode()
        {
            Mode = MoveMode.Drive;
            _flightTimer = 0f;
        }

        private void UpdateGrounded()
        {
            // Sphere cast from just above the kart center down to the wheels, so
            // the ground check stays stable while driving over small pad edges.
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            _isGrounded = Physics.SphereCast(
                origin, _groundCheckRadius, Vector3.down,
                out RaycastHit _, _groundCheckDistance, _groundMask,
                QueryTriggerInteraction.Ignore);
        }

        private void ApplyGravity()
        {
            if (Mode == MoveMode.Flight) { IsGliding = false; return; }

            // Glide: holding jump while falling opens the wings / thrusters and slows the descent.
            bool held = _input != null && _input.JumpHeld;
            IsGliding = Mode == MoveMode.Drive && !_isGrounded && held && _rb.linearVelocity.y < 0.5f && !ControlLocked;
            if (IsGliding)
            {
                _rb.AddForce(Vector3.up * (_gravity * _glideGravityScale), ForceMode.Acceleration);
                if (_rb.linearVelocity.y < -_glideMaxFallSpeed)
                {
                    _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, -_glideMaxFallSpeed, _rb.linearVelocity.z);
                }
                return;
            }
            _rb.AddForce(Vector3.up * _gravity, ForceMode.Acceleration);
        }

        private void ApplySteering()
        {
            float throttle = _input != null ? _input.Throttle : 0f;
            float steer = _input != null ? _input.Steer : 0f;

            float speedFactor = Mathf.Clamp01(Mathf.Abs(throttle));
            transform.Rotate(Vector3.up, steer * _turnSpeed * speedFactor * Time.fixedDeltaTime, Space.World);
        }

        private void ApplyDrive()
        {
            float throttle = _input != null ? _input.Throttle : 0f;

            float targetSpeed = _moveSpeed * SpeedMultiplier;
            if (_boostTimer > 0f)
            {
                targetSpeed *= _boostMultiplier;
            }

            if (Mathf.Abs(throttle) > 0.01f)
            {
                Vector3 forward = transform.forward;
                Vector3 flatVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
                Vector3 intendedVelocity = forward * (targetSpeed * Mathf.Sign(throttle));
                Vector3 newFlat = Vector3.MoveTowards(flatVelocity, intendedVelocity, _acceleration * Time.fixedDeltaTime);
                _rb.linearVelocity = new Vector3(newFlat.x, _rb.linearVelocity.y, newFlat.z);
            }

            // Drag: strong on the ground, light in the air for jumps.
            // While accelerating the drive already sets the target speed; ground drag on top of it capped the
            // kart at ~15 u/s instead of its 30-44 u/s. Drag only brakes the kart once the throttle is released.
            bool accelerating = Mathf.Abs(throttle) > 0.01f;
            _rb.linearDamping = _isGrounded ? (accelerating ? 0f : _groundDrag) : _airDrag;

            CurrentSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
        }

        private void ApplyJump()
        {
            if (_input == null || !_input.ConsumeJump()) return;

            if (_isGrounded)
            {
                // Direct velocity set for a snappy, predictable arcade jump.
                _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, _jumpForce, _rb.linearVelocity.z);
                NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.Jump, 0.5f, Random.Range(0.95f, 1.08f));
                Jumped?.Invoke(false);
                NitroRhythm.Core.RhythmJudge.JudgeNow(this);
            }
            else if (_airJumpsLeft > 0)
            {
                // Double jump: a second, slightly weaker impulse in mid-air (resets the fall).
                _airJumpsLeft--;
                _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, _jumpForce * 0.9f, _rb.linearVelocity.z);
                NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.Jump, 0.55f, 1.35f);
                Jumped?.Invoke(true);
                NitroRhythm.Core.RhythmJudge.JudgeNow(this);
            }
        }

        /// <summary>
        /// Applies a temporary speed boost as a multiplier of the base speed
        /// (used by track speed pads and on-beat rhythm boosts).
        /// </summary>
        public void ApplySpeedBoost(float multiplier, float duration, bool silent = false)
        {
            bool wasIdle = _boostTimer <= 0f;
            _boostMultiplier = Mathf.Max(multiplier, _boostMultiplier);
            _boostTimer = Mathf.Max(duration, _boostTimer);
            if (wasIdle && !silent) NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.Boost, 0.55f);
        }

        /// <summary>
        /// Applies the character's 1..10 stats to the arcade tuning curves.
        /// </summary>
        public void ApplyCharacterStats(int speed, int grip, int power)
        {
            float s = Mathf.Clamp01(speed / 10f);
            float g = Mathf.Clamp01(grip / 10f);
            float p = Mathf.Clamp01(power / 10f);

            _moveSpeed = Mathf.Lerp(30f, 44f, s);
            _turnSpeed = Mathf.Lerp(130f, 200f, g);
            _jumpForce = Mathf.Lerp(11f, 15f, p * 0.6f + g * 0.4f);
        }

        public void TakeDamage(float amount)
        {
            KartHealthSpeed health = GetComponent<KartHealthSpeed>();
            if (health != null)
            {
                health.ApplyVillainHit(amount);
                return;
            }

            Debug.Log($"[{name}] Took {amount} damage!");
        }

        public Transform Transform => transform;

        public bool IsValidTarget => _rb != null && _rb.gameObject.activeSelf && _rb.linearVelocity.magnitude > 0.5f;
    }
}
