using System;
using System.Collections;
using System.Collections.Generic;

namespace GtagPizzaSim
{
    // Lets plain classes run coroutines on the plugin's own object.
    public static class CoroutineManager
    {
        // Whatever the routine waits for runs as part of it: Unity runs each on its own, and after an error in one the rest
        // would wait for it forever. failed: after an error, once every finally has run
        public static void Run(IEnumerator routine, Action failed = null) => Plugin.Instance.StartCoroutine(Steps(routine, failed));

        static IEnumerator Steps(IEnumerator routine, Action failed)
        {
            var open = new Stack<IEnumerator>();
            open.Push(routine);
            while (open.Count > 0)
            {
                IEnumerator now = open.Peek();
                bool more;
                try
                {
                    more = now.MoveNext();
                }
                catch (Exception e)
                {
                    LogManager.Error(e.ToString());
                    foreach (IEnumerator r in open) (r as IDisposable)?.Dispose();
                    failed?.Invoke();
                    yield break;
                }
                if (!more) open.Pop();
                else if (now.Current is IEnumerator inner) open.Push(inner);
                else yield return now.Current;
            }
        }
    }
}
