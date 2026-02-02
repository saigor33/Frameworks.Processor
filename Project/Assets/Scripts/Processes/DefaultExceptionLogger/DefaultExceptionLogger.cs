using System;

namespace Frameworks.Processor
{
    public class DefaultExceptionLogger : IDefaultExceptionLogger
    {
        public void Log(Exception exception)
        {
            UnityEngine.Debug.LogError($"#{UnityEngine.Time.frameCount}: {exception.Message}");
        }
    }
}