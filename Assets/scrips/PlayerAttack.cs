using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player attack with right click and damages what the camera is looking at.
public class PlayerAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Camera playerCamera;

    [Header("Attack")]
    [SerializeField] private float attackCooldown = 0.8f;
    [SerializeField] private float attackRange = 2.5f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float hitDelay = 0.3f; // when in the swing the hit lands

    private float nextAttackTime; // the earliest time i can attack again

    private void Awake()
    {
        // if i didnt drag them in, look for them on the player and its children
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
    }

    private void Update()
    {
        if (Mouse.current == null) return; // no mouse, so nothing to check

        // only attack if i right click and the cooldown is over
        if (Mouse.current.rightButton.wasPressedThisFrame && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            StartAttack();
        }
    }

    private void StartAttack()
    {
        Debug.Log("Attack!");

        if (animator != null)
            animator.SetTrigger("Attack");

        // Invoke waits for hitDelay seconds and then runs DealDamage, so the damage matches the swing
        Invoke(nameof(DealDamage), hitDelay);
    }

    private void DealDamage()
    {
        if (playerCamera == null) return;

        // a ray is an invisible line, this one goes from the camera and straight forward
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        // Raycast checks if the line hits a collider within attackRange, hit saves what it was
        if (Physics.Raycast(ray, out RaycastHit hit, attackRange))
        {
            Debug.Log("Hit: " + hit.collider.name);

            // runs TakeDamage on the thing i hit or its parents
            // DontRequireReceiver means no error if it doesnt have one, like a wall
            hit.collider.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
    }
}