using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using UnityEngine;

namespace Frameworks.Processor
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
            var jsonSerializerOptions = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
                WriteIndented = true
            };
            string dataJson = JsonSerializer.Serialize(exception.Data, jsonSerializerOptions);
            string json = System.Text.RegularExpressions.Regex.Unescape(dataJson);

            Debug.LogError(
                $"#{Time.frameCount}: type={exception.GetType()}, message={exception.Message}\n"
                + $"StackTrace=\n{exception.StackTrace},\n"
                + $"Data=\n{json}"
            );
        }
    }
}