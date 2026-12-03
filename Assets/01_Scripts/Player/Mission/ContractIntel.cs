using UnityEngine;

namespace OperationHeist.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class ContractIntel : MonoBehaviour, IInteractable
    {
        public Collider Target => GetComponent<Collider>();
        public string DisplayName => "Registro de servicio";
        public string Prompt => "[E] Recuperar registro opcional";

        public bool CanInteract(PlayerInteractor actor)
        {
            var mission = actor != null ? actor.GetComponent<LootCarrier>()?.Mission : null;
            return mission != null && mission.Phase == MissionPhase.Playing && !mission.IntelRecovered &&
                actor.CanInteractWith(this);
        }

        public bool TryInteract(PlayerInteractor actor)
        {
            if (!CanInteract(actor)) return false;
            actor.GetComponent<LootCarrier>().Mission.RecoverIntel(this);
            return true;
        }

        public void SetRecovered(bool recovered) => gameObject.SetActive(!recovered);
    }
}
