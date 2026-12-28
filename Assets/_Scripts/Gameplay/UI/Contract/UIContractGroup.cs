using _Scripts.Gameplay.Animate.Player;
using _Scripts.Gameplay.Animate.Rig;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Gameplay.UI.Marker;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace _Scripts.Gameplay.UI.Contract {
    
    public class UIContractGroup : UIBase, IManaged
    {
        [SerializeField]
        private UIMarkerGroup _markerGroup;
        [SerializeField]
        private bool _showContractMarkers;
        [SerializeField]
        private string _contractMarkerTag;

        private List<UIMarker> _contractUIMarkers;
        private int _displayedContractsCount = -1;

        public bool CanTick { get; set; }

        public void Disable()
        {
            CanTick = false;
            gameObject.SetActive(false);
        }

        public void Enable()
        {
            if (CanTick == false)
            {
                CanTick = true;
                gameObject.SetActive(true);
                if (_showContractMarkers)
                {
                    RefreshMarkers();
                }
            }
        }

        public void Setup()
        {
            _markerGroup.gameObject.SetActive(_showContractMarkers);
            _contractUIMarkers = new List<UIMarker>();
            _contractUIMarkers = _markerGroup.GetComponentsInChildren<UIMarker>(true).Where(x => x.gameObject.tag == _contractMarkerTag).ToList();
            
            foreach (UIMarker marker in _contractUIMarkers)
            {
                marker.SetShow(false);
            }
        }

        public void ManagedTick()
        {
            bool showContractGroup = PlayerManager.Instance.CurrentPlayerController.PlayerControllerState == EPlayerControllerState.Contracts && CameraManager.Instance.IsCameraInTransition() == false;

            if (showContractGroup)
            {
                if (CanTick == false)
                {
                    Enable();
                }
            }
            else
            {
                if (CanTick == true)
                {
                    Disable();
                }
            }

            if (CanTick && _showContractMarkers)
            {
                if (_displayedContractsCount != ContractsManager.Instance.DisplayedContractsCount)
                {
                    RefreshMarkers();
                }
                UpdateSelectedMarker();
            }
        }

        private void RefreshMarkers()
        {
            int contractsOnDisplay = ContractsManager.Instance.DisplayedContractsCount;
            _displayedContractsCount = contractsOnDisplay;

            for (int i = 0; i < _contractUIMarkers.Count; i++)  
            {
                if (i < contractsOnDisplay)
                {
                    _contractUIMarkers[i].SetShow(true);                  
                }
                else
                {
                    _contractUIMarkers[i].SetShow(false);
                }
            }
        }

        private void UpdateSelectedMarker()
        {
            int playerSelectedContract = ContractsManager.Instance.PlayerHighlightedContractDisplayIndex;
            for (int i = 0; i <_contractUIMarkers.Count; i++)
            {
                UIMarker uIMarker = _contractUIMarkers[i];
                if (i == playerSelectedContract)
                {
                    uIMarker.SetHighlight(true);
                    
                }
                else
                {
                    uIMarker.SetHighlight(false);
                }
            }
        }

        protected override void Pulse()
        {
            throw new System.NotImplementedException();
        }

        protected override void StopPulse()
        {
            throw new System.NotImplementedException();
        }

        protected override void Feedback()
        {
            throw new System.NotImplementedException();
        }

        protected override void StopFeedback()
        {
            throw new System.NotImplementedException();
        }
    }
    
}
