using System.Collections;
using System.Collections.Generic;
using _Scripts.Gameplay.Architecture.Managers;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Scripts.Gameplay.Architecture.Contracts
{
    public class ContractPageLayout : MonoBehaviour
    {
        [SerializeField] private Transform _contractGroup;
        [SerializeField] private Transform _deadlineGroup;
        [SerializeField] private Vector3 _contractAxis = Vector3.right;
        [SerializeField] private Vector3 _deadlineAxis = Vector3.back;
        [Tooltip("World-space distance between adjacent pages when open.")]
        [SerializeField, Min(0f)] private float _pageSpacing = 0.25f;
        [Tooltip("World-space height offset between stacked pages.")]
        [SerializeField] private float _stackOffset = 0.002f;
        [Tooltip("Opening duration in seconds. Set the last opening curve key to this time.")]
        [FormerlySerializedAs("_animationDuration")]
        [SerializeField, Min(0f)] private float _openDuration = 0.4f;
        [Tooltip("Alpha over time in seconds, from 0 to 1.")]
        [SerializeField] private AnimationCurve _openCurve = AnimationCurve.EaseInOut(0f, 0f, 0.4f, 1f);
        [Tooltip("Closing duration in seconds. Set the last closing curve key to this time.")]
        [SerializeField, Min(0f)] private float _closeDuration = 0.4f;
        [Tooltip("Alpha over time in seconds, from 1 to 0.")]
        [SerializeField] private AnimationCurve _closeCurve = AnimationCurve.EaseInOut(0f, 1f, 0.4f, 0f);
        [SerializeField, Range(0f, 1f)] private float _alpha;

        private readonly List<Page> _contractPages = new List<Page>();
        private readonly List<Page> _deadlinePages = new List<Page>();
        public float Alpha
        {
            get => _alpha;
            set => _alpha = Mathf.Clamp01(value);
        }
        public bool IsAnimating { get; private set; }

        private sealed class Page
        {
            public Transform Actor;
            public Vector3 ActorPosition;
            public Transform Mesh;
            public Vector3 MeshPosition;
            public float MeshCenter;
        }

        private void Awake()
        {
            CachePages(_contractGroup, _contractAxis.normalized, _contractPages);
            CachePages(_deadlineGroup, _deadlineAxis.normalized, _deadlinePages);
        }

        private void LateUpdate()
        {
            bool deadline = ContractsManager.Instance != null && ContractsManager.Instance.IsChoosingDeadline;
            ApplyLayout(deadline ? _deadlineGroup : _contractGroup,
                deadline ? _deadlineAxis.normalized : _contractAxis.normalized,
                deadline ? _deadlinePages : _contractPages);
        }

        private void OnDisable()
        {
            _alpha = 0f;
            IsAnimating = false;
        }

        private void CachePages(Transform group, Vector3 axis, List<Page> pages)
        {
            if (group == null)
            {
                Debug.LogError("Contract page layout group is not assigned.", this);
                enabled = false;
                return;
            }
            if (axis == Vector3.zero)
            {
                Debug.LogError("Contract page layout axis cannot be zero.", this);
                enabled = false;
                return;
            }

            foreach (Transform child in group)
            {
                PageContractActor actor = child.GetComponent<PageContractActor>();
                if (actor == null || actor.TargetRenderer == null)
                {
                    Debug.LogError("Each contract page must have a page actor and renderer.", child);
                    enabled = false;
                    continue;
                }

                Transform mesh = actor.TargetRenderer.transform;
                pages.Add(new Page
                {
                    Actor = child,
                    ActorPosition = child.localPosition,
                    Mesh = mesh,
                    MeshPosition = mesh.localPosition,
                    MeshCenter = Vector3.Dot(group.InverseTransformPoint(actor.TargetRenderer.bounds.center), axis)
                });
            }
        }

        private void ApplyLayout(Transform group, Vector3 axis, List<Page> pages)
        {
            if (group == null || pages.Count == 0)
            {
                return;
            }

            float center = 0f;
            int activeCount = 0;
            foreach (Page page in pages)
            {
                center += page.MeshCenter;
                if (page.Actor.gameObject.activeSelf)
                {
                    activeCount++;
                }
            }
            center /= pages.Count;

            float horizontalScale = group.TransformVector(axis).magnitude;
            float verticalScale = group.TransformVector(Vector3.up).magnitude;
            if (horizontalScale == 0f || verticalScale == 0f)
            {
                Debug.LogError("Contract page layout group cannot have zero scale.", group);
                enabled = false;
                return;
            }

            int index = 0;
            foreach (Page page in pages)
            {
                if (!page.Actor.gameObject.activeSelf)
                {
                    continue;
                }

                float horizontal = center + (index - (activeCount - 1) * 0.5f) * _pageSpacing * _alpha / horizontalScale;
                Vector3 displacement = axis * (horizontal - page.MeshCenter) + Vector3.up * (index * _stackOffset / verticalScale);
                page.Actor.localPosition = page.ActorPosition + displacement;
                if (!page.Mesh.IsChildOf(page.Actor))
                {
                    Vector3 worldDisplacement = group.TransformVector(displacement);
                    page.Mesh.localPosition = page.MeshPosition + page.Mesh.parent.InverseTransformVector(worldDisplacement);
                }
                index++;
            }
        }

        public IEnumerator OpenPages() => AnimateTo(1f, _openCurve, _openDuration);

        public IEnumerator ClosePages() => AnimateTo(0f, _closeCurve, _closeDuration);

        private IEnumerator AnimateTo(float target, AnimationCurve curve, float duration)
        {
            IsAnimating = true;
            float startAlpha = _alpha;
            if (!Mathf.Approximately(startAlpha, target))
            {
                if (duration > 0f && (curve == null || curve.length == 0))
                {
                    Debug.LogError("Contract page animation curve is missing or empty.", this);
                    IsAnimating = false;
                    yield break;
                }

                float elapsed = 0f;
                while (elapsed < duration)
                {
                    Alpha = EvaluateAnimationAlpha(curve, elapsed, startAlpha, target);
                    yield return null;
                    elapsed += Time.deltaTime;
                }
                Alpha = target;
                yield return null;
            }
            IsAnimating = false;
        }

        private static float EvaluateAnimationAlpha(AnimationCurve curve, float elapsed, float startAlpha, float target)
        {
            float curveAlpha = Mathf.Clamp01(curve.Evaluate(elapsed));
            float progress = target > startAlpha ? curveAlpha : 1f - curveAlpha;
            return Mathf.Lerp(startAlpha, target, progress);
        }
    }
}
