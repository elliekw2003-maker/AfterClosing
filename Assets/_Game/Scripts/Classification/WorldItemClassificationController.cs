using System;
using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Items;
using UnityEngine;

namespace AfterClosing.Gameplay.Classification
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WorldItem))]
    public sealed class WorldItemClassificationController : MonoBehaviour, IClassificationTarget
    {
        [SerializeField] private WorldItem _worldItem;
        [SerializeField] private ClassificationDefinition _unregisteredDefinition;
        [SerializeField] private bool _automaticExpiry = true;

        private readonly HashSet<ReturnRoute> _returnRoutes = new HashSet<ReturnRoute>();
        private ITimeSource _timeSource;
        private ClassificationState _state;

        public event Action<AppliedClassification, AppliedClassification> ClassificationChanged;
        public event Action<AppliedClassification> ClassificationExpired;
        public event Action ReturnRouteChanged;

        public WorldItem WorldItem => _worldItem;
        public AppliedClassification CurrentClassification => EnsureState().Current;
        public ReturnRoute ActiveReturnRoute => SelectHighestPriorityRoute();
        public bool IsAuthorizedReturn
        {
            get
            {
                ClassificationState state = EnsureState();
                AppliedClassification applied = state.Current;
                ReturnRoute route = ActiveReturnRoute;
                return state.IsCurrentActive && _worldItem != null &&
                    !_worldItem.IsInstalled && route != null &&
                    route.Accepts(applied.Type, applied.Category);
            }
        }

        private void Reset()
        {
            _worldItem = GetComponent<WorldItem>();
        }

        private void Awake()
        {
            if (_worldItem == null)
            {
                _worldItem = GetComponent<WorldItem>();
            }
            EnsureState();
        }

        private void Update()
        {
            if (_automaticExpiry && _timeSource != null && !_timeSource.IsPaused)
            {
                EnsureState().RefreshExpiry();
            }
        }

        public void Configure(
            WorldItem worldItem,
            ClassificationDefinition unregisteredDefinition,
            ITimeSource timeSource = null,
            bool automaticExpiry = true)
        {
            _worldItem = worldItem == null ? GetComponent<WorldItem>() : worldItem;
            _unregisteredDefinition = unregisteredDefinition;
            _timeSource = timeSource ?? new UnityTimeSource();
            _automaticExpiry = automaticExpiry;
            _state = null;
            EnsureState();
        }

        public bool CanApplyClassification(ClassificationDefinition definition)
        {
            return definition != null && _worldItem != null && !_worldItem.IsInstalled &&
                _worldItem.Definition != null && _worldItem.Definition.CanReceiveLabel &&
                (definition.Type == ClassificationType.Unregistered ||
                 definition.Type == ClassificationType.ReturnItem ||
                 definition.Type == ClassificationType.DisplayItem);
        }

        public bool TryApplyClassification(ClassificationDefinition definition)
        {
            if (!CanApplyClassification(definition))
            {
                return false;
            }

            return definition.Type == ClassificationType.Unregistered
                ? EnsureState().Clear()
                : EnsureState().TryApply(definition);
        }

        public bool ClearClassification()
        {
            return EnsureState().Clear();
        }

        public void EnterReturnRoute(ReturnRoute route)
        {
            if (route != null && _returnRoutes.Add(route))
            {
                ReturnRouteChanged?.Invoke();
            }
        }

        public void ExitReturnRoute(ReturnRoute route)
        {
            if (route != null && _returnRoutes.Remove(route))
            {
                ReturnRouteChanged?.Invoke();
            }
        }

        private ClassificationState EnsureState()
        {
            if (_state != null)
            {
                return _state;
            }

            _timeSource ??= new UnityTimeSource();
            _state = new ClassificationState(_timeSource, _unregisteredDefinition);
            _state.ClassificationChanged += (previous, current) =>
                ClassificationChanged?.Invoke(previous, current);
            _state.ClassificationExpired += expired => ClassificationExpired?.Invoke(expired);
            return _state;
        }

        private ReturnRoute SelectHighestPriorityRoute()
        {
            ReturnRoute selected = null;
            foreach (ReturnRoute route in _returnRoutes)
            {
                if (route == null)
                {
                    continue;
                }
                if (selected == null || route.Priority > selected.Priority ||
                    (route.Priority == selected.Priority &&
                     route.GetInstanceID() < selected.GetInstanceID()))
                {
                    selected = route;
                }
            }
            return selected;
        }
    }
}
