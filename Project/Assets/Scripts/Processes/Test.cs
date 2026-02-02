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

            serialProcessor.StartProcess(Process2Wrapper);
            serialProcessor.StartProcess(Process2Wrapper);

            // serialProcessor.StartProcess(Process1Wrapper());

            // IEnumerator enumerator = Process(prefix: "Test");
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}:ExecuteTest start enumerator");
            // enumerator.MoveNext();
            //
            // // enumerator.
            // // enumerator.Reset();
            // ((IDisposable)enumerator).Dispose();
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: ExecuteTest after Dispose");
            // enumerator.MoveNext();
            // enumerator.MoveNext();
            // enumerator.MoveNext();
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: ExecuteTest after MoveNext 2");

            while (!serialProcessor.isQueueEmpty)
            {
                serialProcessor.Update();
            }

            // утечка:
            // Если IEnumerator отменили, но там уже был начат процесс, а в finally освобождение ресурсов

            Debug.Log($"#{Time.frameCount}: Done");
        }

        IEnumerator Process(string prefix)
        {
            for (int i = 0; i < 5; i++)
            {
                Debug.Log($"#{Time.frameCount}: {prefix}. Process i={i}");
                yield return null;
            }
        }

        IEnumerator Process2Wrapper(IProcessAborter processAborter)
        {
            Debug.Log($"#{Time.frameCount}: {nameof(Process2Wrapper)} enter");
            try
            {
                yield return Process2(processAborter, prefix: "\t");
            }
            finally
            {
                Debug.Log($"#{Time.frameCount}: {nameof(Process2Wrapper)} finally");
            }

            Debug.Log($"#{Time.frameCount}: {nameof(Process2Wrapper)} exit");
        }

        IEnumerator Process2(IProcessAborter processAborter, string prefix)
        {
            Debug.Log($"#{Time.frameCount}:{prefix} {nameof(Process2)} enter");

            try
            {
                for (int i = 0; i < 5; i++)
                {
                    Debug.Log($"#{Time.frameCount}:{prefix} {nameof(Process2)} i={i}");

                    if (i == 3)
                    {
                        processAborter.ThrowAbortException();
                    }

                    // yield return null;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"#{Time.frameCount}: {prefix} {nameof(Process2)} catch {e.Message}");
                throw;
            }
            finally
            {
                Debug.Log($"#{Time.frameCount}: {prefix} {nameof(Process2)} finally");
            }

            Debug.Log($"#{Time.frameCount}:{prefix} {nameof(Process2)} exit");
            yield break;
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