using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f; 

    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rb;
    private Animator animator;

    private void Awake() 
    {
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void OnEnable() => playerControls.Enable();
    private void OnDisable() => playerControls.Disable();

    private void Update() 
    {
        PlayerInput();
        UpdateAnimation();
    }

    private void FixedUpdate() 
    {
        Move();
    }

    private void PlayerInput() 
    {
        movement = playerControls.Movement.Move.ReadValue<Vector2>();
    }

    private void Move() 
    {
        rb.linearVelocity = movement * moveSpeed;
    }

    private void UpdateAnimation()
    {
        if (movement != Vector2.zero)
        {
            animator.SetFloat("moveX", movement.x);
            animator.SetFloat("moveY", movement.y);
            animator.SetFloat("speed", movement.magnitude);
            Debug.Log("X: " + movement.x + " Y: " + movement.y); 
        }
        else
        {
            animator.SetFloat("speed", 0);
        }
    }
}