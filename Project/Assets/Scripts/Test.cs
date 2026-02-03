using System;
using System.Collections;
using UnityEngine;

namespace Frameworks.Processor
{
    public class Test : MonoBehaviour
    {
        bool _process2WrapperCancelReached;

        [ContextMenu(itemName: "ExecuteTest")]
        void ExecuteTest()
        {
            var processFactory = new ProcessFactory(new DefaultExceptionLogger());
            var serialProcessor = new SerialProcessor(processFactory);

            serialProcessor.StartProcess(RootProcess);

            // IProcessHandler processHandler1 = serialProcessor.StartProcess(Process2Wrapper);
            // IProcessHandler processHandler2 = serialProcessor.StartProcess(Process2Wrapper);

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
                // if (_process2WrapperCancelReached)
                // {
                //     processHandler1.RequestCancel();
                //     _process2WrapperCancelReached = false;
                // }

                serialProcessor.Update();
            }

            // утечка:
            // Если IEnumerator отменили, но там уже был начат процесс, а в finally освобождение ресурсов

            Debug.Log($"#{Time.frameCount}: Done");
        }

        IEnumerator RootProcess()
        {
            yield return null;
            yield return InnerProcess1();
        }

        IEnumerator InnerProcess1()
        {
            yield return InnerProcess2();
        }

        IEnumerator InnerProcess2()
        {
            yield return InnerProcess3();
        }

        IEnumerator InnerProcess3()
        {
            yield return InnerProcess4();
        }

        IEnumerator InnerProcess4()
        {
            yield return null;
            throw new Exception(message: "Test exception");
        }

        IEnumerator Process(string prefix)
        {
            for (int i = 0; i < 5; i++)
            {
                Debug.Log($"#{Time.frameCount}: {prefix}. Process i={i}");
                yield return null;
            }
        }

        IEnumerator Process2Wrapper(IProcessAborter processAborter, ICancellationToken cancellationToken)
        {
            Debug.Log($"#{Time.frameCount}: {nameof(Process2Wrapper)} enter");

            yield return null;

            _process2WrapperCancelReached = true;

            yield return null;

            if (cancellationToken.isCancelRequested)
            {
                processAborter.ThrowAbortException();
            }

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

            for (int i = 0; i < 5; i++)
            {
                Debug.Log($"#{Time.frameCount}:{prefix} {nameof(Process2)} i={i}");

                if (i == 3)
                {
                    processAborter.ThrowAbortException();
                }

                yield return null;
            }

            Debug.Log($"#{Time.frameCount}:{prefix} {nameof(Process2)} exit");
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