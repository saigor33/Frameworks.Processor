using System;
using UnityEngine;

namespace Client.Frameworks.Processor.Demo
{
    public static class DemoLog
    {
        public static void Log(string message)
        {
            Debug.Log($"Frame #{Time.frameCount}:{message}");
        }

        public static void LogWarning(string message)
        {
            Debug.LogWarning($"Frame #{Time.frameCount}:{message}");
        }

        public static void LogError(string message)
        {
            Debug.LogError($"Frame #{Time.frameCount}:{message}");
        }

        public static void LogException(Exception exception)
        {
            Debug.LogError($"Frame #{Time.frameCount}:{exception}");
        }
    }
}
