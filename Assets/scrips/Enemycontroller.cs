using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// The enemy walks between patrol points, chases the player when it sees them
// and attacks when it gets close enough.
public class Enemycontroller : MonoBehaviour
{
    // enum is a list of the things the enemy can be doing, it can only be one at a time
    private enum State { Patrol, Chase, Attack }

    [Header("References")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private Transform player;

    [Header("Patrol")]
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float patrolwaittime = 1f;
    [SerializeField] private float stopAtDistance = 0.5f;

    [Header("Chase")]
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float detectRange = 12f;
    // loseRange is bigger than detectRange so the enemy doesnt keep switching back and forth at the edge
    [SerializeField] private float loseRange = 18f;
    [SerializeField] private bool needLineOfSight = true;
    [SerializeField] private float eyeHeight = 1f;
    // obstacleMask is which layers can block the view, ~0 means all of them
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Attack")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float hitDelay = 0.4f;     // when in the swing the hit lands

    private NavMeshAgent _agent;
    private Animator _animator;
    private Health _playerHealth;
    private Health _ownHealth;

    private State _state = State.Patrol;
    private int _currentPatrolIndex;
    private bool _isWaiting;
    private bool _isDead;
    private float _nextAttackTime;

    private void Awake()
    {
        // NavMeshAgent is what moves the enemy around and finds the way
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponentInChildren<Animator>();
        _ownHealth = GetComponent<Health>();

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
            _playerHealth = player.GetComponent<Health>();
    }

    private void OnEnable()
    {
        // run HandleDeath when this enemy dies
        if (_ownHealth != null)
            _ownHealth.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        if (_ownHealth != null)
            _ownHealth.OnDeath -= HandleDeath;
    }

    private void Start()
    {
        _agent.speed = patrolSpeed;
        GoToPatrolPoint();
    }

    private void Update()
    {
        if (_isDead) return;

        UpdateState();
        UpdateAnimations();
    }

    private void UpdateState()
    {
        if (player == null)
        {
            Patrol();
            return;
        }

        // how far away the player is, and if the player is dead
        float distance = Vector3.Distance(transform.position, player.position);
        bool playerDead = _playerHealth != null && _playerHealth.IsDead;

        // switch does different things depending on what state the enemy is in
        switch (_state)
        {
            case State.Patrol:
                if (!playerDead && distance <= detectRange && CanSeePlayer())
                    StartChase();
                else
                    Patrol();
                break;

            case State.Chase:
                if (playerDead || distance > loseRange)
                    StopChase();
                else if (distance <= attackRange)
                    StartAttack();
                else
                    _agent.SetDestination(player.position);
                break;

            case State.Attack:
                if (playerDead)
                    StopChase();
                // the extra 0.5 stops it from flickering between chasing and attacking
                else if (distance > attackRange + 0.5f)
                    ResumeChase();
                else
                    TryAttack();
                break;
        }
    }

    // stop waiting at the patrol point and start running after the player
    private void StartChase()
    {
        StopAllCoroutines();
        _isWaiting = false;
        _state = State.Chase;
        _agent.isStopped = false;
        _agent.speed = chaseSpeed;
    }

    private void ResumeChase()
    {
        _state = State.Chase;
        _agent.isStopped = false;
        _agent.speed = chaseSpeed;
    }

    private void StopChase()
    {
        _state = State.Patrol;
        _agent.isStopped = false;
        _agent.speed = patrolSpeed;
        GoToPatrolPoint();
    }

    private void StartAttack()
    {
        _state = State.Attack;
        _agent.isStopped = true;
    }

    private bool CanSeePlayer()
    {
        if (!needLineOfSight) return true;

        // shoot the line from eye height and not from the feet
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * eyeHeight;

        // Linecast draws an invisible line to the player and checks if something is in the way
        // if it hits something, we can only see the player if the thing we hit is the player
        if (Physics.Linecast(origin, target, out RaycastHit hit, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player || hit.transform.IsChildOf(player);
        }
        return true;
    }
    // first turn smoothly towards the player (y is 0 so it doesnt tilt), then attack if the cooldown is over
    private void TryAttack()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);

        // wait for the cooldown so it doesnt attack every frame
        if (Time.time < _nextAttackTime) return;
        _nextAttackTime = Time.time + attackCooldown;

        if (_animator != null)
            _animator.SetTrigger("Attack");

        StartCoroutine(DealDamage());
    }

    // IEnumerator (coroutine) lets the function pause and continue later
    private IEnumerator DealDamage()
    {
        yield return new WaitForSeconds(hitDelay);

        if (_isDead || player == null || _playerHealth == null) yield break;

        // check again so the player can dodge by moving away before the hit lands
        if (Vector3.Distance(transform.position, player.position) <= attackRange + 0.5f)
            _playerHealth.TakeDamage(attackDamage);
    }
    // when the enemy reaches a patrol point it waits a bit there
    private void Patrol()
    {
        if (_isWaiting || patrolPoints.Length == 0) return;

        if (!_agent.pathPending && _agent.remainingDistance <= stopAtDistance)
        {
            StartCoroutine(WaitAtPatrolPoint());
        }
    }

    private IEnumerator WaitAtPatrolPoint()
    {
        _isWaiting = true;
        _agent.isStopped = true;

        yield return new WaitForSeconds(patrolwaittime);

        _agent.isStopped = false;
        // % makes it go back to the first point after the last one
        _currentPatrolIndex = (_currentPatrolIndex + 1) % patrolPoints.Length;
        GoToPatrolPoint();
        _isWaiting = false;
    }

    private void GoToPatrolPoint()
    {
        if (patrolPoints.Length == 0) return;

        _agent.SetDestination(patrolPoints[_currentPatrolIndex].position);
    }

    // ---------- Animation and death ----------

    private void UpdateAnimations()
    {
        if (_animator == null) return;

        // sqrMagnitude is the speed squared, used to check if it is actually moving
        var isMoving = !_agent.isStopped && _agent.velocity.sqrMagnitude > 0.01f;
        _animator.SetFloat("Walk", isMoving ? 1f : 0f);
    }

    // stops everything and plays the death animation
    private void HandleDeath()
    {
        if (_isDead) return;
        _isDead = true;

        StopAllCoroutines();
        _agent.isStopped = true;

        if (_animator != null)
        {
            _animator.SetFloat("Walk", 0f);
            _animator.SetTrigger("Death");
        }
    }
    // draws circles in the editor when the enemy is selected
    // yellow is how far it can detect and red is how far it can attack
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}