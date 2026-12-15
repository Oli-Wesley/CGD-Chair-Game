using System;
using UnityEngine;
using InteractionTypes;


namespace Interaction
{
    [RequireComponent(typeof(SphereCollider))]
    public class RubbishGrabber : MonoBehaviour
    {
        [Header("Rubbish Grabber Settings")] 
        [Tooltip("Suction radius around this object's center")]
        [SerializeField] private float grabRadius = 6f;

        [Tooltip("Distance to center at which rubbish is despawned")]
        [SerializeField] private float consumeDistance = 0.75f;

        [Tooltip("Speed multiplier applied to RubbishManager's base flySpeed")]
        [SerializeField] private float pullSpeedMultiplier = 1.25f;

        [Tooltip("Arc height while flying into the grabber (0 = straight line)")]
        [SerializeField] private float arcHeight = 0.5f;

        [Tooltip("The type of rubbish this grabber accepts. None = any")] 
        [SerializeField] private RubbishType acceptedType = RubbishType.NONE;
        
        [Tooltip("Optional point to suck items into (defaults to this Transform)")]
        [SerializeField] private Transform targetPoint;


        #region Events

        public event Action<RubbishType> OnRubbishGrabbed;

        #endregion

        #region Variables

        public Transform TargetTransform => targetPoint != null ? targetPoint : transform;
        public float GrabRadiusSqr => grabRadius * grabRadius;
        public float ConsumeDistanceSqr => consumeDistance * consumeDistance;
        public float PullSpeedMultiplier => pullSpeedMultiplier;
        public float ArcHeight => arcHeight;
        
        #endregion

        #region Getters 
        
        public RubbishType AcceptedType => acceptedType;

        public bool CanAccept(RubbishType rubbishType)
        {
            return acceptedType == RubbishType.NONE || acceptedType == rubbishType;
        }
        
        #endregion

        
        #region Setup

        private void OnEnable()
        {
            RubbishManager.Instance?.RegisterGrabber(this);
        }

        private void OnDisable()
        {
            RubbishManager.Instance?.UnregisterGrabber(this);
        }

        public void NotifyGrabbed(RubbishType type)
        {
            OnRubbishGrabbed?.Invoke(type);
        }
        
        #endregion

        #region Debug

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Vector3 center = TargetTransform.position;
            Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.35f);
            Gizmos.DrawWireSphere(center, grabRadius);

            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(center, consumeDistance);
        }
#endif
        
        #endregion
    }
}

