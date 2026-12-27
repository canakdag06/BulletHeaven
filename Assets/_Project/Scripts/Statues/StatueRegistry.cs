using System.Collections.Generic;

namespace BulletHeaven.Statues
{
    /// <summary>Statues spawned for the current map.</summary>
    public static class StatueRegistry
    {
        private static readonly List<Statue> _active = new();

        public static IReadOnlyList<Statue> Active => _active;
        public static int Count => _active.Count;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _active.Clear();
        }

        public static void Register(Statue statue)
        {
            if (statue == null || _active.Contains(statue)) return;
            _active.Add(statue);
        }

        public static void Unregister(Statue statue)
        {
            _active.Remove(statue);
        }

        public static bool AllActivated()
        {
            if (_active.Count == 0) return false;

            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i] == null || !_active[i].IsActivated)
                    return false;
            }

            return true;
        }
    }
}
