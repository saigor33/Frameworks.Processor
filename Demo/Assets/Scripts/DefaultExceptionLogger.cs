using System;
using System.Collections;
using System.Text;
using Frameworks.Processor;
using UnityEngine;

namespace Client.Frameworks.Processor.Demo
{
    public class DefaultExceptionLogger : IDefaultExceptionLogger
    {
        public void Log(Exception exception)
        {
            LogException(exception);

            switch (exception)
            {
                case AggregateException aggregateException:
                    foreach (Exception innerException in aggregateException.InnerExceptions)
                    {
                        Log(innerException);
                    }

                    break;
                default:
                    if (exception.InnerException != null)
                    {
                        Log(exception.InnerException);
                    }

                    break;
            }
        }

        void LogException(Exception exception)
        {
            var stringBuilder = new StringBuilder();
            stringBuilder.AppendLine($"#{Time.frameCount}: Process exception.");
            stringBuilder.AppendLine($"\tType={exception.GetType()}");
            stringBuilder.AppendLine($"\tMessage={exception.Message},");
            stringBuilder.AppendLine($"\tStackTrace=\n\t\t{exception.StackTrace},");
            stringBuilder.AppendLine($"\tData=");
            stringBuilder.AppendLine($"\t\t[");

            foreach (DictionaryEntry entry in exception.Data)
            {
                string key = entry.Key.ToString();
                string value = entry.Value.ToString();
                stringBuilder.AppendLine($"\t\t\t ['{key}'] - {value}");
            }

            stringBuilder.AppendLine($"\t\t]");

            Debug.LogError(stringBuilder);
        }
    }
}