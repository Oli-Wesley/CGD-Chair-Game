using UnityEngine;
using Player;
using Interaction;
using InteractionTypes;
using System.Collections.Generic;
using NUnit.Framework;

public class ConveyorBelt : MonoBehaviour 
{

    //moving objects speed
    [SerializeField] private float beltSpeed = 4f;

    //rubbush acceleration speed
    [SerializeField] private float rubbushAcceleration = 20f;


    //how strong the player push is 
    [SerializeField] private float playerAcceleration = 4f;

    //direction the conveyor push's
    [SerializeField] private Vector3 direction = Vector3.right;

    //stores rigid body's already affected
    private HashSet<Rigidbody> movedObjects = new();

    private void FixedUpdate()
    {
        movedObjects.Clear();
    }

    private void OnTriggerStay(Collider other)
    {

        Debug.Log("Conveyor detected: " + other.gameObject.name);

        Rigidbody rb = other.attachedRigidbody;

        //ignore anything without a rigidbody
        if (rb == null || rb.isKinematic)
            return;

        //check for player
        bool isPlayer = rb.GetComponent<PlayerController>() != null;

        //check for rubbish 
        IInteractable rubbish = rb.GetComponent<IInteractable>();

        //only collect idle rubbish 
        bool isRubbish = rubbish != null && rubbish.interactableState == InteractableState.IDLE;

        //ignore everything outside of player and rubbish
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