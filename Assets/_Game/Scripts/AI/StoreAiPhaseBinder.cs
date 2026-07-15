using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Store;
using UnityEngine;

namespace AfterClosing.AI
{
    [DefaultExecutionOrder(-850)]
    [DisallowMultipleComponent]
    public sealed class StoreAiPhaseBinder : MonoBehaviour, IStoreAiDebugSource
    {
        [SerializeField] private StoreScheduleEventDispatcher _dispatcher;
        [SerializeField] private StorePhaseDirector _director;
        [SerializeField] private string _channel = StoreScheduleChannels.StoreAi;
        [SerializeField] private MonoBehaviour[] _agentBehaviours =
            Array.Empty<MonoBehaviour>();

        private IStoreAiAgent[] _agents = Array.Empty<IStoreAiAgent>();
        private StoreScheduleEventDispatcher _subscribedDispatcher;
        private StorePhaseDirector _subscribedDirector;
        private bool _isAiActive;

        public event Action<bool> AiActiveChanged;

        public bool IsAiActive => _isAiActive;

        public int AgentCount => _agents.Length;

        public string DebugDisplayName => name;

        public string DebugState => _isAiActive
            ? $"Active ({_agents.Length} agents)"
            : $"Dormant ({_agents.Length} agents)";

        public Vector3 DebugPosition => transform.position;

        private void Awake()
        {
            RebuildAgentCache();
        }

        private void OnEnable()
        {
            Subscribe();
            ReplayCurrentState();
        }

        private void OnDisable()
        {
            ApplyState(false, true);
            Unsubscribe();
        }

        private void OnValidate()
        {
            _channel = string.IsNullOrWhiteSpace(_channel)
                ? StoreScheduleChannels.StoreAi
                : _channel.Trim();
        }

        public void Configure(
            StoreScheduleEventDispatcher dispatcher,
            StorePhaseDirector director,
            MonoBehaviour[] agentBehaviours,
            string channel = StoreScheduleChannels.StoreAi)
        {
            Unsubscribe();
            _dispatcher = dispatcher;
            _director = director != null
                ? director
                : dispatcher == null ? null : dispatcher.Director;
            _agentBehaviours = agentBehaviours ?? Array.Empty<MonoBehaviour>();
            _channel = string.IsNullOrWhiteSpace(channel)
                ? StoreScheduleChannels.StoreAi
                : channel.Trim();
            RebuildAgentCache();
            Subscribe();
            ReplayCurrentState();
        }

        public void ReplayCurrentState()
        {
            StorePhase phase = _director == null
                ? StorePhase.Open
                : _director.CurrentPhase;
            bool shouldBeActive = StoreAiActivationPolicy.IsActiveByDefault(phase);
            if (_dispatcher != null && _dispatcher.TryGetAiState(_channel, out bool cueState))
            {
                shouldBeActive = cueState;
            }

            ApplyState(shouldBeActive, true);
        }

        public void RebuildAgentCache()
        {
            if (_agentBehaviours == null || _agentBehaviours.Length == 0)
            {
                _agents = Array.Empty<IStoreAiAgent>();
                return;
            }

            int validCount = 0;
            for (int i = 0; i < _agentBehaviours.Length; i++)
            {
                if (_agentBehaviours[i] is IStoreAiAgent)
                {
                    validCount++;
                }
            }

            if (validCount == 0)
            {
                _agents = Array.Empty<IStoreAiAgent>();
                return;
            }

            var agents = new IStoreAiAgent[validCount];
            int writeIndex = 0;
            for (int i = 0; i < _agentBehaviours.Length; i++)
            {
                if (_agentBehaviours[i] is IStoreAiAgent agent)
                {
                    agents[writeIndex++] = agent;
                }
            }

            _agents = agents;
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_dispatcher != null && _subscribedDispatcher != _dispatcher)
            {
                if (_subscribedDispatcher != null)
                {
                    _subscribedDispatcher.AiActivationCueTriggered -= HandleAiCue;
                }

                _dispatcher.AiActivationCueTriggered += HandleAiCue;
                _subscribedDispatcher = _dispatcher;
            }

            if (_director != null && _subscribedDirector != _director)
            {
                if (_subscribedDirector != null)
                {
                    UnsubscribeDirector(_subscribedDirector);
                }

                _director.PhaseChanged += HandlePhaseChanged;
                _director.PhaseReapplied += HandlePhaseReapplied;
                _subscribedDirector = _director;
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedDispatcher != null)
            {
                _subscribedDispatcher.AiActivationCueTriggered -= HandleAiCue;
                _subscribedDispatcher = null;
            }

            if (_subscribedDirector != null)
            {
                UnsubscribeDirector(_subscribedDirector);
                _subscribedDirector = null;
            }
        }

        private void UnsubscribeDirector(StorePhaseDirector director)
        {
            director.PhaseChanged -= HandlePhaseChanged;
            director.PhaseReapplied -= HandlePhaseReapplied;
        }

        private void HandleAiCue(StoreAiActivationCueDefinition cue)
        {
            if (cue == null ||
                !string.Equals(cue.Channel, _channel, StringComparison.Ordinal))
            {
                return;
            }

            ApplyState(cue.Active, false);
        }

        private void HandlePhaseChanged(StorePhaseChange _)
        {
            ReplayCurrentState();
        }

        private void HandlePhaseReapplied(StoreClockSnapshot _)
        {
            ReplayCurrentState();
        }

        private void ApplyState(bool isActive, bool forceReplay)
        {
            bool stateChanged = _isAiActive != isActive;
            _isAiActive = isActive;

            for (int i = 0; i < _agents.Length; i++)
            {
                IStoreAiAgent agent = _agents[i];
                if (agent != null && (forceReplay || agent.IsStoreAiActive != isActive))
                {
                    agent.SetStoreAiActive(isActive);
                }
            }

            if (stateChanged)
            {
                AiActiveChanged?.Invoke(isActive);
            }
        }
    }
}
