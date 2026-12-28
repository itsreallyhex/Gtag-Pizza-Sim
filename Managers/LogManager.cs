using System;

namespace GtagPizzaSim
{
    public static class LogManager
    {
        static Action<string> info, warn, error;

        public static void Init(Action<string> toInfo, Action<string> toWarn, Action<string> toError) => (info, warn, error) = (toInfo, toWarn, toError);

        public static void Info(string message) => info?.Invoke(message);
        public static void Warn(string message) => warn?.Invoke(message);
        public static void Error(string message) => error?.Invoke(message);
    }
}
