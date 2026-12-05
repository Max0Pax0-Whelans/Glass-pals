using System.Collections.Generic;
using UnityEngine;

public enum InputScheme { WASD, ArrowKeys }

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Glass Height Input")]
    public KeyCode raiseKey = KeyCode.Q;
    public KeyCode lowerKey = KeyCode.E;

    [Header("Input")]
    public InputScheme inputScheme = InputScheme.WASD;

    [Header("Movement")]
    public float speed = 5f;
    public float runSpeed = 9f;
    public KeyCode runningKey = KeyCode.LeftShift;

    [Header("Jumping")]
    public KeyCode jumpKey = KeyCode.Space;
    public float jumpForce = 5f;
    public float groundCheckDistance = 0.2f;
    public LayerMask groundLayers = ~0;

    [Header("Running")]
    public bool canRun = true;
    public bool IsRunning { get; private set; }

    public List<System.Func<float>> speedOverrides = new List<System.Func<float>>();

    private Rigidbody rb;
    private Vector2 inputVector;
    private bool jumpRequested = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        float h = 0f, v = 0f;
        if (inputScheme == InputScheme.WASD)
        {
            if (Input.GetKey(KeyCode.A)) h -= 1f;
            if (Input.GetKey(KeyCode.D)) h += 1f;
            if (Input.GetKey(KeyCode.S)) v -= 1f;
            if (Input.GetKey(KeyCode.W)) v += 1f;
        }
        else
        {
            if (Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.UpArrow)) v += 1f;
        }

        IsRunning = canRun && Input.GetKey(runningKey);

        inputVector = new Vector2(h, v);
        if (inputVector.sqrMagnitude > 1f) inputVector.Normalize();

        // --- USE STATIC INSTANCE ---
        // If GlassCarryManager.Instance exists in this scene, send inputs to it
        if (GlassCarryManager.Instance != null)
        {
            float raiseInput = 0f;
            if (Input.GetKey(raiseKey)) raiseInput += 1f;
            if (Input.GetKey(lowerKey)) raiseInput -= 1f;

            if (inputScheme == InputScheme.WASD)
                GlassCarryManager.Instance.SetRaiseInputA(raiseInput);
            else
                GlassCarryManager.Instance.SetRaiseInputB(raiseInput);
        }

        if (Input.GetKeyDown(jumpKey))
        {
            jumpRequested = true;
        }
    }

    void FixedUpdate()
    {
        float targetSpeed = IsRunning ? runSpeed : speed;
        if (speedOverrides.Count > 0)
            targetSpeed = speedOverrides[speedOverrides.Count - 1]();

        rb.linearVelocity = new Vector3(
            inputVector.x * targetSpeed,
            rb.linearVelocity.y,
            inputVector.y * targetSpeed);

        if (inputVector.sqrMagnitude > 0.01f)
        {
            Vector3 lookDir = new Vector3(inputVector.x, 0f, inputVector.y);
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, targetRot, 720f * Time.fixedDeltaTime));
        }

        if (jumpRequested)
        {
            if (Physics.Raycast(transform.position, Vector3.down, groundCheckDistance, groundLayers, QueryTriggerInteraction.Ignore))
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
            }
            jumpRequested = false;
        }
    }
}