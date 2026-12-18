using System.Collections.Generic;
using UnityEngine;

namespace DeadSignal
{
    public enum ZombieState
    {
        Wander,
        Investigate,
        Alert,
        Chase,
        Search
    }

    /// <summary>
    /// FSM + memory + hearing response. Each zombie owns its own state, path, timers and last-known data.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ZombieBrain : MonoBehaviour
    {
        [Header("Identity")]
        public string zombieId = "Z-01";

        [Header("References")]
        public ZombiePerception perception;
        public ZombieSeparation separation;
        public GridPathfinder2D pathfinder;
        public PlayerController2D player;
        public PlayerHealth playerHealth;
        public AudioManager audioManager;
        public SpriteRenderer visualRenderer;
        public CharacterAnimator2D animator;
        public GameObject alertMarker;
        public LayerMask wallMask;

        [Header("Movement")]
        public float wanderSpeed = 1.3f;
        public float searchSpeed = 1.95f;
        public float chaseSpeed = 3.35f;
        public float lungeSpeed = 5.2f;
        public float acceleration = 18f;
        public float waypointTolerance = 0.4f;

        [Header("Senses")]
        public float wanderRadius = 5f;
        public float hearingRadius = 9f;
        public float hearingSensitivity = 1f;

        [Header("Pack behaviour")]
        public float spawnGrace = 4.5f;
        public float alertDuration = 0.42f;
        public float lungeRange = 2.7f;
        public float lungeCooldown = 3.4f;
        public float lungeDuration = 0.35f;
        public float shriekRadius = 15f;
        public float shriekCooldown = 10f;
        [Range(0f, 1f)] public float shriekChance = 0.7f;
        public float flankStrength = 1.5f;

        [Header("Attack")]
        public float attackRange = 1.45f;
        public int attackDamage = 10;
        public float attackCooldown = 1.2f;
        [Tooltip("Damage dealt by a body-contact bite. Physics collision guarantees this fires when the infected touches the player.")]
        public int contactDamage = 7;
        public float contactBiteCooldown = 0.75f;

        [Header("Timers")]
        public float investigateDuration = 4.5f;
        public float searchDuration = 9f;
        public float repathInterval = 0.4f;
        public float chaseRepathDistance = 0.8f;

        [Header("Home")]
        public Vector2 homePosition;

        public ZombieState State { get; private set; } = ZombieState.Wander;
        public string TransitionInfo { get; private set; } = "SPAWN -> WANDER: patrol";
        public Vector2 LastKnownPlayerPosition { get; private set; }
        public Vector2 LastHeardPosition { get; private set; }
        public Vector2 Facing => _facing;
        public Vector2 CurrentDestination => _destination;
        public bool HasDestination => _hasDestination;
        public bool HasVisual => perception != null && perception.HasVisual;
        public float MemoryAge => _lastSeenTime < 0f ? -1f : Time.time - _lastSeenTime;
        public IReadOnlyList<Vector2> CurrentPath => _path;
        public Vector2 NextWaypoint => _path != null && _pathIndex < _path.Count ? _path[_pathIndex] : _destination;
        public ZombiePerception Perception => perception;
        public string Id => zombieId;
        public bool IsLunging => Time.time < _lungeUntil;
        public int FlankSign => _flankSign;
        public float StateAge => Time.time - _stateEnterTime;

        private Rigidbody2D _rb;
        private readonly List<Vector2> _path = new List<Vector2>();
        private int _pathIndex;
        private Vector2 _destination;
        private Vector2 _lastKnown;
        private Vector2 _lastHeard;
        private Vector2 _facing = Vector2.down;
        private bool _hasDestination;
        private float _lastSeenTime = -1f;
        private float _nextRepath;
        private float _nextAttack;
        private float _stateEnterTime;
        private float _wanderPauseUntil;
        private float _investigateUntil;
        private float _searchUntil;
        private float _nextSearchPointTime;
        private int _searchVisits;
        private Vector2 _searchCenter;
        private bool _hasPendingNoise;
        private NoiseEvent _pendingNoise;
        private float _groanTimer;
        private float _waddleTime;
        private float _alertUntil;
        private float _spawnGraceUntil;
        private float _nextShriek;
        private float _nextLunge;
        private float _lungeUntil;
        private float _nextContactBite;
        private Vector2 _lastProgressPosition;
        private float _nextProgressCheck;
        private int _stuckCount;
        private string _lastHeardSource = string.Empty;
        private int _flankSign = 1;
        private Vector3 _visualBasePosition;
        private Vector3 _visualBaseScale = Vector3.one;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _flankSign = (Mathf.Abs(zombieId.GetHashCode()) % 2 == 0) ? 1 : -1;
            _nextShriek = Time.time + Random.Range(4f, 10f);
            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponent<CharacterAnimator2D>();
            }

            if (visualRenderer != null)
            {
                _visualBasePosition = visualRenderer.transform.localPosition;
                _visualBaseScale = visualRenderer.transform.localScale;
            }
        }

        private void OnEnable()
        {
            NoiseSystem.NoiseEmitted += HandleNoise;
        }

        private void Start()
        {
            if (player == null && GameManager.Instance != null)
            {
                player = GameManager.Instance.player;
            }

            if (playerHealth == null && player != null)
            {
                playerHealth = player.GetComponent<PlayerHealth>();
            }

            if (perception != null)
            {
                perception.player = player;
            }

            if (homePosition == Vector2.zero)
            {
                homePosition = transform.position;
            }

            _groanTimer = Random.Range(5f, 12f);
            _spawnGraceUntil = Time.time + spawnGrace;
            _lastProgressPosition = _rb.position;
            _nextProgressCheck = Time.time + 0.7f;
            ChangeState(ZombieState.Wander, "spawn patrol");
            TransitionInfo = "SPAWN -> WANDER: patrol";
            PickWanderTarget();
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                Brake();
                return;
            }

            if (player == null || playerHealth == null || playerHealth.IsDead)
            {
                Brake();
                return;
            }

            if (perception != null)
            {
                perception.facingDirection = _facing;
            }

            bool inSpawnGrace = Time.time < _spawnGraceUntil;
            bool sees = !inSpawnGrace && perception != null && perception.CanSeePlayer(out _);
            if (sees)
            {
                _lastKnown = player.transform.position;
                _lastSeenTime = Time.time;

                if (State == ZombieState.Alert)
                {
                    // Track the target while the startle animation plays out.
                    _facing = ((Vector2)player.transform.position - _rb.position).normalized;
                    if (Time.time >= _alertUntil)
                    {
                        ChangeState(ZombieState.Chase, "target acquired");
                        TryShriek();
                    }
                }
                else if (State != ZombieState.Chase)
                {
                    ChangeState(ZombieState.Alert, "movement detected");
                    _alertUntil = Time.time + alertDuration;
                    _facing = ((Vector2)player.transform.position - _rb.position).normalized;
                }
            }
            else if (State == ZombieState.Chase)
            {
                // Lead the search slightly in the direction the player was moving.
                Vector2 lead = player.MoveDirection.sqrMagnitude > 0.01f
                    ? (Vector2)player.transform.position + player.MoveDirection.normalized * 1.3f
                    : _lastKnown;
                ChangeState(ZombieState.Search, "lost visual");
                BeginSearch(lead);
            }
            else if (State == ZombieState.Alert)
            {
                ChangeState(ZombieState.Search, "contact lost during alert");
                BeginSearch(_lastKnown);
            }

            if (!inSpawnGrace)
            {
                HandlePendingNoise();
            }
            TickState();
            CheckProgress();
            UpdateVisuals();
            UpdateGroans();
        }

        private void TickState()
        {
            switch (State)
            {
                case ZombieState.Wander:
                    TickWander();
                    break;
                case ZombieState.Investigate:
                    TickInvestigate();
                    break;
                case ZombieState.Alert:
                    TickAlert();
                    break;
                case ZombieState.Chase:
                    TickChase();
                    break;
                case ZombieState.Search:
                    TickSearch();
                    break;
            }
        }

        private void TickWander()
        {
            if (!_hasDestination || !HasUsablePath())
            {
                if (Time.time < _wanderPauseUntil)
                {
                    Brake();
                    return;
                }

                PickWanderTarget();
                if (!_hasDestination)
                {
                    Brake();
                    _wanderPauseUntil = Time.time + 1.5f;
                    return;
                }
            }

            FollowPath(wanderSpeed);

            if (!HasUsablePath())
            {
                _hasDestination = false;
                _wanderPauseUntil = Time.time + Random.Range(1.1f, 2.6f);
            }
        }

        private void TickInvestigate()
        {
            if (HasUsablePath())
            {
                float speed = searchSpeed;
                if (!string.IsNullOrEmpty(_lastHeardSource) && _lastHeardSource.Contains("shriek"))
                {
                    speed += 0.75f;
                }
                FollowPath(speed);
            }
            else
            {
                Brake();
                LookAround();
            }

            if (Time.time >= _investigateUntil && !HasUsablePath())
            {
                ChangeState(ZombieState.Wander, "nothing found");
                _wanderPauseUntil = Time.time + Random.Range(0.4f, 1.2f);
            }
        }

        private void TickChase()
        {
            if (player == null)
            {
                return;
            }

            Vector2 playerPosition = player.transform.position;
            float distance = Vector2.Distance(_rb.position, playerPosition);
            if (distance <= attackRange)
            {
                Brake();
                _facing = (playerPosition - _rb.position).normalized;
                if (Time.time >= _nextAttack)
                {
                    Attack();
                }
                return;
            }

            // Close-range lunge: a short, telegraphed burst of speed.
            if (distance <= lungeRange && Time.time >= _nextLunge && HasVisual)
            {
                _lungeUntil = Time.time + lungeDuration;
                _nextLunge = Time.time + lungeCooldown + Random.Range(0f, 0.8f);
                animator?.PulseStep();
            }

            float speed = IsLunging ? lungeSpeed : chaseSpeed;

            // Inside the final approach, steer straight at the player instead of following
            // grid nodes. This removes the "walk past the player then turn around" look and
            // lets the body collision press in for a contact bite.
            if (distance <= 3.4f && HasVisual)
            {
                Vector2 closeDirection = playerPosition - _rb.position;
                if (closeDirection.sqrMagnitude < 0.0001f)
                {
                    Brake();
                    return;
                }

                closeDirection.Normalize();
                _facing = closeDirection;
                Vector2 desired = closeDirection * speed;
                if (separation != null)
                {
                    desired += separation.Calculate();
                }

                _rb.linearVelocity = Vector2.MoveTowards(
                    _rb.linearVelocity, desired, acceleration * Time.deltaTime);
                return;
            }

            Vec2CheckRepath(GetChaseTarget(distance), true);
            FollowPath(speed);
        }

        private void TickAlert()
        {
            Brake();
            if (player != null)
            {
                _facing = ((Vector2)player.transform.position - _rb.position).normalized;
            }

            if (Time.time >= _alertUntil)
            {
                ChangeState(ZombieState.Chase, "startle complete");
                TryShriek();
            }
        }

        /// <summary>
        /// While far away, zombies bias toward opposite sides of the player so a group
        /// surrounds instead of forming a conga line. Close in, they commit to the player.
        /// </summary>
        private Vector2 GetChaseTarget(float distance)
        {
            Vector2 playerPosition = player.transform.position;
            if (distance < 3.2f || flankStrength <= 0.01f || pathfinder == null)
            {
                return playerPosition;
            }

            Vector2 fromPlayer = (_rb.position - playerPosition);
            if (fromPlayer.sqrMagnitude < 0.001f)
            {
                return playerPosition;
            }

            fromPlayer.Normalize();
            Vector2 perpendicular = new Vector2(-fromPlayer.y, fromPlayer.x) * _flankSign;
            float blend = Mathf.Clamp01((distance - 3.2f) / 4f);
            Vector2 flank = playerPosition + perpendicular * (flankStrength * blend);
            return pathfinder.IsWalkableWorld(flank) ? flank : playerPosition;
        }

        private void TickSearch()
        {
            if (HasUsablePath())
            {
                FollowPath(searchSpeed);
                return;
            }

            Brake();
            LookAround();

            if (Time.time >= _searchUntil)
            {
                ChangeState(ZombieState.Wander, "search timed out");
                _wanderPauseUntil = Time.time + Random.Range(0.5f, 1.5f);
                return;
            }

            if (Time.time >= _nextSearchPointTime)
            {
                _searchVisits++;
                if (_searchVisits > 5)
                {
                    ChangeState(ZombieState.Wander, "search points exhausted");
                    _wanderPauseUntil = Time.time + Random.Range(0.5f, 1.5f);
                    return;
                }

                Vector2 point = pathfinder != null
                    ? pathfinder.GetRandomPointNear(_searchCenter, 2.8f)
                    : _searchCenter + Random.insideUnitCircle * 2.8f;

                SetDestination(point);
                _nextSearchPointTime = Time.time + 2.2f;
            }
        }

        private void Vec2CheckRepath(Vector2 target, bool isChase)
        {
            if (Time.time < _nextRepath)
            {
                return;
            }

            float moved = Vector2.Distance(target, _destination);
            if (isChase && moved < chaseRepathDistance && HasUsablePath())
            {
                _nextRepath = Time.time + repathInterval;
                return;
            }

            SetDestination(target);
        }

        private void Attack()
        {
            if (playerHealth == null || player == null)
            {
                return;
            }

            // At point-blank range the shapes are already touching, so skip the line test
            // (it can fail when the ray starts inside the target).
            float distance = Vector2.Distance(_rb.position, player.transform.position);
            if (perception != null && !perception.DebugHasLineOfSight() && distance > 1.05f)
            {
                return;
            }

            _nextAttack = Time.time + attackCooldown;
            playerHealth.TakeDamage(attackDamage, _rb.position);
            audioManager?.PlayZombieAttack();
            animator?.PulseStep();
        }

        /// <summary>
        /// Physical contact bite. Called by the physics engine while the player is pressed
        /// against this body, so touching an infected always draws blood even if the path
        /// follower or vision cone is between decisions.
        /// </summary>
        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision == null || collision.collider == null)
            {
                return;
            }

            if (collision.collider.GetComponentInParent<PlayerHealth>() == null)
            {
                return;
            }

            TryContactBite();
        }

        private void TryContactBite()
        {
            if (Time.time < _spawnGraceUntil || Time.time < _nextContactBite)
            {
                return;
            }

            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying ||
                playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            _nextContactBite = Time.time + contactBiteCooldown;
            _nextAttack = Mathf.Max(_nextAttack, Time.time + 0.2f);
            playerHealth.TakeDamage(contactDamage, _rb.position);
            audioManager?.PlayZombieAttack();
            animator?.PulseStep();

            if (player != null)
            {
                _lastKnown = player.transform.position;
                _lastSeenTime = Time.time;
                _facing = ((Vector2)player.transform.position - _rb.position).normalized;
            }

            if (State != ZombieState.Chase)
            {
                ChangeState(ZombieState.Chase, "contact bite");
            }
        }

        /// <summary>
        /// Occasionally screams on first contact, broadcasting the player's position to the horde.
        /// Other zombies receive it through the normal noise bus and investigate.
        /// </summary>
        private void TryShriek()
        {
            if (Time.time < _nextShriek || Random.value > shriekChance || player == null)
            {
                return;
            }

            _nextShriek = Time.time + shriekCooldown;
            NoiseSystem.Emit(player.transform.position, shriekRadius, "infected shriek");
            audioManager?.PlayZombieGroan(0f);
            animator?.PulseStep();
        }

        private void PickWanderTarget()
        {
            if (pathfinder == null)
            {
                _hasDestination = false;
                return;
            }

            Vector2 center = homePosition == Vector2.zero ? (Vector2)transform.position : homePosition;
            for (int i = 0; i < 8; i++)
            {
                Vector2 candidate = pathfinder.GetRandomPointNear(center, wanderRadius);
                if (Vector2.Distance(candidate, _rb.position) < 1.2f)
                {
                    continue;
                }

                SetDestination(candidate);
                if (HasUsablePath())
                {
                    return;
                }
            }

            _hasDestination = false;
        }

        private void BeginSearch(Vector2 center)
        {
            _searchCenter = center;
            _searchUntil = Time.time + searchDuration;
            _nextSearchPointTime = Time.time + 1.2f;
            _searchVisits = 0;
            SetDestination(center);
        }

        private void HandlePendingNoise()
        {
            if (!_hasPendingNoise)
            {
                return;
            }

            NoiseEvent noise = _pendingNoise;
            _hasPendingNoise = false;

            if (State == ZombieState.Chase && HasVisual)
            {
                return;
            }

            _lastHeard = noise.Position;
            _lastHeardSource = noise.Source;

            if (State != ZombieState.Investigate)
            {
                ChangeState(ZombieState.Investigate, $"heard {noise.Source}");
            }

            _investigateUntil = Time.time + investigateDuration;
            SetDestination(noise.Position);
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (Time.timeScale <= 0f || playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            float distance = Vector2.Distance(_rb.position, noise.Position);
            if (distance > noise.Radius * Mathf.Max(0.1f, hearingSensitivity))
            {
                return;
            }

            if (State == ZombieState.Chase && HasVisual)
            {
                return;
            }

            _pendingNoise = noise;
            _hasPendingNoise = true;
        }

        private void SetDestination(Vector2 position)
        {
            if (pathfinder == null)
            {
                _hasDestination = false;
                return;
            }

            _destination = position;
            _hasDestination = true;
            _path.Clear();
            _pathIndex = 0;

            List<Vector2> result = pathfinder.FindPath(_rb.position, position);
            if (result != null)
            {
                _path.AddRange(result);
            }

            _nextRepath = Time.time + repathInterval;
        }

        private bool HasUsablePath()
        {
            return _hasDestination && _path.Count > 0 && _pathIndex < _path.Count;
        }

        private void FollowPath(float speed)
        {
            if (!HasUsablePath())
            {
                Brake();
                return;
            }

            Vector2 position = _rb.position;
            Vector2 waypoint = _path[_pathIndex];

            if (Vector2.Distance(position, waypoint) <= waypointTolerance)
            {
                _pathIndex++;
                if (_pathIndex >= _path.Count)
                {
                    _hasDestination = false;
                }
                return;
            }

            Vector2 direction = (waypoint - position).normalized;
            _facing = direction;

            Vector2 desired = direction * speed;
            if (separation != null)
            {
                desired += separation.Calculate();
            }

            if (desired.sqrMagnitude > 0.001f)
            {
                Vector2 normalized = desired.normalized;
                if (Vector2.Dot(normalized, direction) < 0.3f)
                {
                    desired = direction * speed;
                }
            }

            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, desired, acceleration * Time.deltaTime);
        }

        private void Brake()
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero, acceleration * 2f * Time.deltaTime);
            }
        }

        private void LookAround()
        {
            // Keep the last body facing. The 8-way sprite is snapped to 45-degree steps,
            // so oscillating the facing vector here made idle zombies flicker between
            // rotations. Idle breathing in CharacterAnimator2D supplies the life instead.
        }

        /// <summary>
        /// Detects a zombie grinding against geometry with a live path and forces a fresh
        /// route. Without this they can pin themselves to a corner and look brain-dead.
        /// </summary>
        private void CheckProgress()
        {
            if (!HasUsablePath())
            {
                _lastProgressPosition = _rb.position;
                return;
            }

            // Do not count the deliberate stand-still while biting or starting up.
            if (State == ZombieState.Alert)
            {
                return;
            }

            if (State == ZombieState.Chase && player != null &&
                Vector2.Distance(_rb.position, player.transform.position) <= attackRange + 0.35f)
            {
                _lastProgressPosition = _rb.position;
                return;
            }

            if (Time.time < _nextProgressCheck)
            {
                return;
            }

            float moved = Vector2.Distance(_rb.position, _lastProgressPosition);
            _lastProgressPosition = _rb.position;
            _nextProgressCheck = Time.time + 0.6f;

            if (moved >= 0.12f)
            {
                _stuckCount = 0;
                return;
            }

            _stuckCount++;
            if (_stuckCount < 2)
            {
                return;
            }

            _stuckCount = 0;
            _hasDestination = false;
            _path.Clear();
            _rb.linearVelocity = Vector2.zero;
            _nextProgressCheck = Time.time + 1f;

            if (State == ZombieState.Chase && player != null)
            {
                SetDestination(player.transform.position);
            }
            else if (State == ZombieState.Investigate)
            {
                SetDestination(_lastHeard);
            }
            else if (State == ZombieState.Search)
            {
                SetDestination(_searchCenter);
            }
            else
            {
                PickWanderTarget();
            }
        }

        private void UpdateVisuals()
        {
            if (alertMarker != null)
            {
                bool showAlert = State == ZombieState.Alert ||
                                 (State == ZombieState.Chase && StateAge < 0.9f);
                if (alertMarker.activeSelf != showAlert)
                {
                    alertMarker.SetActive(showAlert);
                }
            }

            if (animator != null)
            {
                animator.Facing = _facing;
                return;
            }

            if (visualRenderer == null)
            {
                return;
            }

            Vector3 scale = _visualBaseScale;
            scale.x = Mathf.Abs(scale.x) * (_facing.x < -0.05f ? -1f : 1f);
            visualRenderer.transform.localScale = scale;

            float speed = _rb != null ? _rb.linearVelocity.magnitude : 0f;
            float bobSpeed = speed > 2f ? 11f : 6.5f;
            _waddleTime += Time.deltaTime * bobSpeed;
            float bob = Mathf.Sin(_waddleTime) * (speed > 0.1f ? 0.028f : 0.008f);
            visualRenderer.transform.localPosition = _visualBasePosition + new Vector3(0f, bob, 0f);
        }

        private void UpdateGroans()
        {
            _groanTimer -= Time.deltaTime;
            if (_groanTimer > 0f || audioManager == null || player == null)
            {
                return;
            }

            _groanTimer = State == ZombieState.Chase ? Random.Range(4f, 8f) : Random.Range(8f, 17f);
            float distance = Vector2.Distance(transform.position, player.transform.position);
            audioManager.PlayZombieGroan(distance);
        }

        private void ChangeState(ZombieState next, string reason)
        {
            if (State == next && Time.time - _stateEnterTime < 0.05f)
            {
                return;
            }

            string previous = State.ToString().ToUpperInvariant();
            State = next;
            _stateEnterTime = Time.time;
            TransitionInfo = $"{previous} -> {next.ToString().ToUpperInvariant()}: {reason}";
            _path.Clear();
            _pathIndex = 0;
            _hasDestination = false;
            _nextRepath = 0f;
            _nextSearchPointTime = Time.time + 1.2f;
        }

        private void OnDisable()
        {
            NoiseSystem.NoiseEmitted -= HandleNoise;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, perception != null ? perception.visionRadius : 8f);

            Gizmos.color = new Color(0.3f, 0.85f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, hearingRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(LastKnownPlayerPosition, 0.3f);
        }
    }
}
