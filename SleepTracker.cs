using System.Collections.Generic;

namespace SleepNotifier
{
    internal sealed class SleepTracker<T>
    {
        private readonly HashSet<T> _previous = new HashSet<T>();
        private readonly HashSet<T> _entered = new HashSet<T>();

        public bool Update(ICollection<T> sleepers)
        {
            _entered.Clear();
            foreach (T sleeper in sleepers)
            {
                if (!_previous.Contains(sleeper))
                    _entered.Add(sleeper);
            }

            if (_entered.Count == 0 && _previous.Count == sleepers.Count)
                return false;

            _previous.Clear();
            _previous.UnionWith(sleepers);
            return true;
        }

        public bool JustEntered(T player) => _entered.Contains(player);

        public void Reset()
        {
            _previous.Clear();
            _entered.Clear();
        }
    }
}
