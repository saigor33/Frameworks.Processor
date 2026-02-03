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
            var jsonSerializerOptions = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
                WriteIndented = true
            };
            string dataJson = JsonSerializer.Serialize(exception.Data, jsonSerializerOptions);
            string json = System.Text.RegularExpressions.Regex.Unescape(
                dataJson
            );
            Debug.LogError(
                $"#{Time.frameCount}: {exception.Message}, "
                + $"Data ={json}"
            );
        }
    }
}