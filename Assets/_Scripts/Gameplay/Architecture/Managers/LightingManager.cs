using _Scripts.Gameplay.General.Lights;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Managers {
    
    public class LightingManager : GameManager<LightingManager>, IManager
    {
        #region Lights
        private Light _sun;
        private Light _moon;

        public Light Sun
        {
            get 
            { 
                if (!_sun)
                {
                    GameObject lightGO = GameObject.FindGameObjectWithTag("Light_Sun");
                    if (lightGO)
                    {
                        _sun = lightGO.GetComponent<Light>();
                    }
                }
                return _sun; 
            }
        }

        public Light Moon
        {
            get 
            {
                if (!_moon)
                {
                    GameObject lightGO = GameObject.FindGameObjectWithTag("Light_Moon");
                    if (lightGO)
                    {
                        _moon = lightGO.GetComponent<Light>();
                    }
                }
                return _moon; 
            }
        }

        [Header("Room lighting")]
        private List<Candle> _roomCandles = new List<Candle>();
        #endregion

        public void ManagedPostInGameLoad()
        {
            _roomCandles = FindObjectsByType<Candle>(FindObjectsSortMode.None).ToList();
        }

        public void AddCandle(Candle candle)
        {
            if (!_roomCandles.Contains(candle))
            {
                _roomCandles.Add(candle);
            }
        }
        public void RemoveCandle(Candle candle)
        {
            if (_roomCandles.Contains(candle))
            {
                _roomCandles.Remove(candle);
            }
        }
        [ContextMenu("Start night time lighting")]
        public void StartNightTime()
        {
            foreach (var candle in _roomCandles)
            {
                candle.TryLightOn(true);
            }
        }
        [ContextMenu("Stop night time lighting")]
        public void StopNightTime()
        {
            foreach (var candle in _roomCandles)
            {
                // Assuming there is a method to turn off the candle light
                candle.TryLightOn(false);
            }
        }

    }
    
}
