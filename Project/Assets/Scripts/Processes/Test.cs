using System;
using System.Collections;
using UnityEngine;

namespace Frameworks.Processor
{
    public class Test : MonoBehaviour
    {
        [ContextMenu(itemName: "ExecuteTest")]
        void ExecuteTest()
        {
            var serialProcessor = new SerialProcessor(new DefaultExceptionLogger());
            serialProcessor.StartProcess(Process1Wrapper());
            serialProcessor.StartProcess(Process1Wrapper());

            while (!serialProcessor.isQueueEmpty)
            {
                serialProcessor.Update();
            }

            // утечка:
            // Если IEnumerator отменили, но там уже был начат процесс, а в finally освобождение ресурсов

            Debug.Log($"#{Time.frameCount}: Done");
        }

        IEnumerator Process1Wrapper()
        {
            Debug.Log($"#{Time.frameCount}: {nameof(Process1Wrapper)} enter");

            try
            {
                yield return Process1();

                Debug.Log($"#{Time.frameCount}: {nameof(Process1Wrapper)} try finished");
            }
            finally
            {
                Debug.Log($"#{Time.frameCount}: {nameof(Process1Wrapper)} finally");
            }

            Debug.Log($"#{Time.frameCount}: {nameof(Process1Wrapper)} exit");
        }

        IEnumerator Process1()
        {
            Debug.Log($"#{Time.frameCount}: {nameof(Process1)} enter");

            try
            {
                Debug.Log($"#{Time.frameCount}: {nameof(Process1)} 1 try");
            }

            // catch (Exception e)
            // {
            //     UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 1 catch");
            // }
            finally
            {
                Debug.Log($"#{Time.frameCount}: {nameof(Process1)} 1 finally");
            }

            yield return null;

            try
            {
                Debug.Log($"#{Time.frameCount}: {nameof(Process1)} 2 try");
                throw new Exception(message: "test");
            }

            // catch (Exception e)
            // {
            //     UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 2 catch");
            // }
            finally
            {
                Debug.Log($"#{Time.frameCount}: {nameof(Process1)} 2 finally");
            }

            Debug.Log($"#{Time.frameCount}: {nameof(Process1)} exit");
        }
    }
}