using UnityEngine;
using InteractionTypes;

namespace Interaction
{
    [RequireComponent(typeof(Collider))]
    public class IInteractable : MonoBehaviour
    {
        public RubbishType rubbishType;
        public InteractableState interactableState = InteractableState.IDLE;
    
        // This is done the way it is below for alpha. Once we have a model, the code below can essentially be removed
        private void Awake() => UpdateRubbishColour();
        private void OnValidate() => UpdateRubbishColour();

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock mpb;
        private Renderer _renderer; 

        public void UpdateRubbishColour()
        {
            _renderer ??= GetComponent<Renderer>();
            mpb ??= new MaterialPropertyBlock();
            
            var colour = RubbishHelper.GetColourForRubbishType(rubbishType);
            
            _renderer.GetPropertyBlock(mpb);
            mpb.SetColor(ColorId, colour);
            _renderer.SetPropertyBlock(mpb);
        }
        
        // TODO: on new manager just set itself to disabled. (ready to be respawned)
        private void OnTriggerEnter(Collider collider)
        {
            var killVolume = collider.gameObject.GetComponent<KillVolume>();
            
            if (killVolume == null)
                return;
            if (killVolume.WillKill(KillVolume.Tags.KillRubbish))
                GameObject.Destroy(this.gameObject);
        }
    } 
}


