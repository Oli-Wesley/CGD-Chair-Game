using UnityEngine;
using Player;
using Interaction;
using InteractionTypes;
using System.Collections.Generic;

public class ConveyorBelt : MonoBehaviour 
{
    [SerializeField] private float beltSpeed = 4f;

    [SerializeField] private float rubbushAcceleration = 20f;

    [SerializeField] private float playerAcceleration = 4f;

    [SerializeField] private Vector3 direction = Vector3.right;

    private HashSet<Rigidbody> movedObjects = new();

    private void FixedUpdate()
    {
        movedObjects.Clear();
    }

    private void OnTriggerStay(Collider other)
    {

        Debug.Log("Conveyor detected: " + other.gameObject.name);

        Rigidbody rb = other.attachedRigidbody;

        if (rb == null || rb.isKinematic)
            return;

        bool isPlayer = rb.GetComponent<PlayerController>() != null;

        IInteractable rubbish = rb.GetComponent<IInteractable>();

        bool isRubbish = rubbish != null && rubbish.interactableState == InteractableState.IDLE;

        if (!isPlayer && !isRubbish)
            return;

        if (!movedObjects.Add(rb))
            return;

        Vector3 moveDirection = transform.TransformDirection(direction).normalized;

        float acceleration = isPlayer ? playerAcceleration : rubbushAcceleration;

        float currentSpeed = Vector3.Dot(rb.linearVelocity, moveDirection);

        float force = Mathf.Clamp((beltSpeed - currentSpeed) / Time.fixedDeltaTime, 0f, acceleration);

        Debug.Log("Applying conveyor force: " + force);

        rb.AddForce(moveDirection * force, ForceMode.Acceleration);
    }

    }