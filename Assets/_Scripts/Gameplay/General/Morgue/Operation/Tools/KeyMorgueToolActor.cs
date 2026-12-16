using _Scripts.Gameplay.General.Morgue.Operation.Tools.Profiles;
using UnityEngine;

namespace _Scripts.Gameplay.General.Morgue.Operation.Tools {
    
    public class KeyMorgueToolActor : MorgueToolActor
    {
        public override ToolProfileScriptableObject ToolProfile =>  null;

        public override void EnterHouseThroughChute()
        {
            throw new System.NotImplementedException();
        }

        public override void ToggleCollision(bool set)
        {
            throw new System.NotImplementedException();
        }

        public override void ToggleProne(bool set)
        {
            throw new System.NotImplementedException();
        }
    }
    
}
