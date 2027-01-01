using _Scripts.CautionaryTalesScripts;
using _Scripts.Gameplay.ActionSequence;
using _Scripts.Gameplay.Animate.Player;
using _Scripts.Gameplay.Animate.Rig;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Morgue.Operation.Tools;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Org;
using DG.Tweening;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Scripts.Gameplay.General.Lights {

    public class Candle : MonoBehaviour, IMorgueReactable, IInteractable
    {
        [SerializeField]
        private Light _candleLight;

        [SerializeField] private FloatTweenerProfile _normalBehaviour;
        [SerializeField] private FloatTweenerProfile _successBehaviour;
        [SerializeField] private FloatTweenerProfile _penaltyBehaviour;
        [SerializeField] private FloatTweenerProfile _perfectTimingAvailableBehaviour;

        [SerializeField]
        private Vector2 _randomLight_Delay = new Vector2(0.75f, 2.5f);

        #region Interaction
        [Header("Interaction")]
        [SerializeField]
        private bool _allowInteraction = false;
        [Tooltip("Shared by all interactable candles. Event must be DayAny_LightCandle.")]
        [SerializeField]
        private RoutineActionSequence _lightSequence;
        [Tooltip("Where the player's hand moves to when lighting this candle.")]
        [SerializeField]
        private Transform _handTarget;
        [SerializeField]
        private float _lightHoldDuration = 0.5f;
        [SerializeField]
        private Vector2 _burnDurationRange = new Vector2(60.0f, 120.0f);
        [SerializeField, Range(0.0f, 1.0f)]
        private float _lowLightPortion = 0.2f;
        [SerializeField, Range(0.0f, 1.0f)]
        private float _lowIntensityMultiplier = 0.3f;

        private PlayerController _activePlayer;
        private PlayerCharacterAnimator _activeAnimator;
        private MorgueToolActor _candleTool;
        private bool _sequenceConfigured;
        private bool _ownsSequence;
        private float _burnDuration;
        private float _burnTimer;

        private bool IsLit => _candleLight.enabled;
        private bool IsLightLow => _burnTimer <= _burnDuration * _lowLightPortion;

        private float BaseIntensity
        {
            get
            {
                if (!_allowInteraction)
                {
                    return _defaultIntensity;
                }

                float lowDuration = _burnDuration * _lowLightPortion;
                float ratio = lowDuration > 0.0f ? Mathf.Clamp01(_burnTimer / lowDuration) : 1.0f;
                return Mathf.Lerp(_defaultIntensity * _lowIntensityMultiplier, _defaultIntensity, ratio);
            }
        }
        #endregion

        //Tweeners
        private Tweener _intensityTweener = null;
        private Tweener _colourTweener = null;

        private float _reactionTimer = 0.0f;
        private float _currentIntensity;
        private float _defaultIntensity;

        void Start()
        {
            if (_candleLight == null)
                _candleLight = GetComponent<Light>();
            if (_candleLight == null)
            {
                Debug.LogError("Candle script requires a Light component!");
                enabled = false;
                return;
            }

            _defaultIntensity = _candleLight.intensity;
            LightingManager.Instance.AddCandle(this);

            if (_allowInteraction)
            {
                _candleLight.enabled = false;
                ConfigureSequence();
            }
        }

        private void OnDisable()
        {
            if (_ownsSequence)
            {
                _lightSequence.Stop();
            }
        }

        private void OnDestroy()
        {
            LightingManager.Instance.RemoveCandle(this);
        }

        public void OnSuccessReaction()
        {
            CTGlobal.KillActiveTween(ref _intensityTweener);
            TweenFloat(ref _intensityTweener, BaseIntensity, _successBehaviour.Value, _successBehaviour.Duration, _successBehaviour.Ease);
            _intensityTweener.OnComplete(() => TweenFloat(ref _intensityTweener, _successBehaviour.Value, BaseIntensity, 1.0f, Ease.Linear));

        }

        public void OnPenaltyReaction()
        {
            return;
            CTGlobal.KillActiveTween(ref _intensityTweener);
            TweenFloat(ref _intensityTweener, _defaultIntensity, _penaltyBehaviour.Value, _penaltyBehaviour.Duration, _penaltyBehaviour.Ease);
            _intensityTweener.OnComplete(() => TweenFloat(ref _intensityTweener, _candleLight.intensity, _defaultIntensity,1.0f, Ease.Linear));
        }

        public void OnReaction(EMorgueStimulus stimulus)
        {
            if (stimulus == EMorgueStimulus.Operation_SuccessInput)
            {
                OnSuccessReaction();
            }
            else if (stimulus == EMorgueStimulus.Operation_FailureInput)
            {
                OnPenaltyReaction();
            }
        }

        void Update()
        {
            if (_allowInteraction && !TickBurnTimer())
            {
                return;
            }

            if (_intensityTweener == null || _intensityTweener.IsPlaying() == false)
            {
                float baseIntensity = BaseIntensity;
                float randomIntensity = Random.Range(baseIntensity - 0.2f, baseIntensity + 0.2f);
                float randomDuration = Random.Range(0.05f, 0.2f);
                TweenFloat(ref _intensityTweener, _candleLight.intensity, randomIntensity, randomDuration, _normalBehaviour.Ease);
            }
        }

        public void TweenFloat(ref Tweener tweener, float from, float to, float duration, Ease easeType)
        {
            tweener = DOVirtual.Float(from, to, duration, value =>
            {
                _candleLight.intensity = value;
            }).SetEase(easeType);
        }

        private bool TickBurnTimer()
        {
            if (!IsLit)
            {
                return false;
            }

            _burnTimer -= Time.deltaTime;
            if (_burnTimer > 0.0f)
            {
                return true;
            }

            CTGlobal.KillActiveTween(ref _intensityTweener);
            _candleLight.enabled = false;
            return false;
        }

        public void TryLightOn(bool delay = false)
        {
            // interactable candles are only lit by the player
            if (_allowInteraction)
            {
                return;
            }

            if (!delay)
            {
                OnSuccessReaction();
                EnableLight();
            }
            else
            {
                float randomDelay = Random.RandomRange(_randomLight_Delay.x, _randomLight_Delay.y);
                StartCoroutine(LightOnDelay(randomDelay));
            }
        }

        private IEnumerator LightOnDelay(float delay)
        {
            yield return TaskManager.Instance.WaitForSecondsPool.Get(delay);

            EnableLight();
        }

        private void EnableLight()
        {
            _candleLight.enabled = true;
        }

        #region Interaction
        private void ConfigureSequence()
        {
            ActionSequenceSettings settings = _lightSequence != null ? _lightSequence.ActionSequenceSettings : null;
            if (settings == null || settings.ActionSequenceEvent != EActionSequenceEvent.DayAny_LightCandle ||
                !settings.LockPlay || settings.IsCritical || _handTarget == null)
            {
                Debug.LogError("Interactable candle requires a hand target and a non-critical, locking light candle action sequence.", this);
                return;
            }

            _sequenceConfigured = true;
        }

        public bool IsInteractable(IInteractor interactor = null)
        {
            if (!_allowInteraction || !_sequenceConfigured || _lightSequence.IsPlaying())
            {
                return false;
            }

            if (!CollectibleManager.Instance.IsItemUnlocked(ECollectibleItem.Candle))
            {
                return false;
            }

            return !IsLit || IsLightLow;
        }

        public bool OnInteract(IInteractor interactor = null)
        {
            if (IsInteractable(interactor) == false) return false;

            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
            GameObject candleActor = CollectibleManager.Instance.GetItemActor(ECollectibleItem.Candle);
            MorgueToolActor candleTool = candleActor != null ? candleActor.GetComponent<MorgueToolActor>() : null;

            if (pc == null || pc.PlayerCharacterAnimator == null || candleTool == null ||
                pc.PlayerCharacterAnimator.GetRigTargetTransform(ERigBehaviourType.Player_PulleyHandle) == null)
            {
                Debug.LogError("Cannot light candle: the player, candle tool or hand rig target is missing.", this);
                return false;
            }

            // The sequence is shared, so the routine is only assigned while this candle is using it
            if (!ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_LightCandle, OnInteractRoutine))
            {
                return false;
            }

            _activePlayer = pc;
            _candleTool = candleTool;
            _ownsSequence = true;
            _lightSequence.Stopped += OnLightSequenceStopped;

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_LightCandle))
            {
                ReleaseSequence();
                return false;
            }

            return true;
        }

        private IEnumerator OnInteractRoutine()
        {
            _activePlayer.ClearInput();
            _activePlayer.Event_TryEquipTool(_candleTool);
            if (_activePlayer.EquippedOperatingTool != _candleTool)
            {
                Debug.LogError("Cannot light candle: the candle tool could not be equipped.", this);
                ReleaseSequence();
                yield break;
            }

            PlayerCharacterAnimator pcAnimator = _activeAnimator = _activePlayer.PlayerCharacterAnimator;
            pcAnimator.SetRigTargetTransform(ERigBehaviourType.Player_PulleyHandle, _handTarget);

            bool rigBlendFinished = false;

            if (pcAnimator.TriggerRigTransition(ERigBehaviourType.Player_PulleyHandle,
                    () => rigBlendFinished = true, 1.0f, 2.5f))
            {
                yield return new WaitUntil(() => rigBlendFinished);

                Ignite();
                yield return TaskManager.Instance.WaitForSecondsPool.Get(_lightHoldDuration);

                rigBlendFinished = false;
                if (pcAnimator.TriggerRigTransition(ERigBehaviourType.Player_PulleyHandle,
                        () => rigBlendFinished = true, 0.0f, 1.0f))
                {
                    DetachRigTarget();
                    yield return new WaitUntil(() => rigBlendFinished);
                }
            }

            DetachRigTarget();
            _activeAnimator = null;
            UnequipCandleTool();
            ReleaseSequence();
        }

        private void Ignite()
        {
            _burnDuration = Random.Range(_burnDurationRange.x, _burnDurationRange.y);
            _burnTimer = _burnDuration;
            EnableLight();
            OnSuccessReaction();
        }

        private void OnLightSequenceStopped()
        {
            if (_activeAnimator != null)
            {
                DetachRigTarget();
                _activeAnimator.TriggerRigTransition(ERigBehaviourType.Player_PulleyHandle, null, 0.0f, 1.0f);
                _activeAnimator = null;
            }

            UnequipCandleTool();
            ReleaseSequence();
        }

        private void DetachRigTarget()
        {
            Transform target = _activeAnimator != null
                ? _activeAnimator.GetRigTargetTransform(ERigBehaviourType.Player_PulleyHandle)
                : null;
            if (target != null)
            {
                target.SetParent(null);
            }
        }

        private void UnequipCandleTool()
        {
            if (_activePlayer != null && _candleTool != null && _activePlayer.EquippedOperatingTool == _candleTool)
            {
                _activePlayer.Event_TryUnequipTool();
            }
        }

        private void ReleaseSequence()
        {
            if (!_ownsSequence)
            {
                return;
            }

            _lightSequence.Stopped -= OnLightSequenceStopped;
            ActionSequenceManager.Instance?.UnassignEventRoutine(EActionSequenceEvent.DayAny_LightCandle, OnInteractRoutine);
            _activePlayer = null;
            _candleTool = null;
            _ownsSequence = false;
        }
        #endregion

        //public void TweenFloat(ref Tweener tweener, float startValue, float targetValue, float duration, Ease easeType)
        //{
        //    tweener = DOTween.To(() => _currentIntensity, x => _currentIntensity = x, targetValue, duration);
        //}
    }
}
