using System;
using System.Collections.Generic;

namespace AfterClosing.Gameplay.Store
{
    internal sealed class TriggerMembershipRegistry<TTarget>
        where TTarget : class
    {
        private readonly Dictionary<TTarget, HashSet<int>> _members =
            new Dictionary<TTarget, HashSet<int>>();

        public bool Enter(TTarget target, int colliderId)
        {
            if (target == null)
            {
                return false;
            }

            if (!_members.TryGetValue(target, out HashSet<int> colliders))
            {
                colliders = new HashSet<int>();
                _members.Add(target, colliders);
            }

            bool wasEmpty = colliders.Count == 0;
            colliders.Add(colliderId);
            return wasEmpty && colliders.Count > 0;
        }

        public bool Exit(TTarget target, int colliderId)
        {
            if (target == null || !_members.TryGetValue(target, out HashSet<int> colliders))
            {
                return false;
            }

            colliders.Remove(colliderId);
            if (colliders.Count > 0)
            {
                return false;
            }

            _members.Remove(target);
            return true;
        }

        public void Clear(Action<TTarget> onRemoved)
        {
            if (onRemoved != null)
            {
                foreach (TTarget target in _members.Keys)
                {
                    onRemoved(target);
                }
            }

            _members.Clear();
        }
    }
}
