using UnityEngine;
using Fighter.Simulation.Core;

namespace Fighter.Characters
{
    [CreateAssetMenu(fileName = "Assist_New", menuName = "Fighter25D/Assist Data")]
    public class AssistDataSO : ScriptableObject
    {
        public AssistSlotType SlotType;
        public string AssistName;
        public string CategoryTag; // e.g. "PROJECTILE", "ANTI-AIR", "LOCKDOWN"
        public MoveKind SimMove;
        public float CooldownSeconds = 3.5f;
    }
}
