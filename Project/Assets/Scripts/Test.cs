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

            // var serialProcessor = new SerialProcessor(processFactory);
            // var serialProcessorWrapper = new SerialProcessorWrapper(serialProcessor);

            var updateSerialProcessorDriver = new UpdateProcessorDriver<SerialProcessor>();
            var updateParallelProcessorDriver = new UpdateProcessorDriver<ParallelProcessor>();
            var processorsFactory = new ProcessorsFactory(
                processFactory,
                updateSerialProcessorDriver,
                updateParallelProcessorDriver
            );

            ISerialProcessor serialProcessor = processorsFactory.CreateSerialProcessor();

            // ExceptionProcessTest2222(ExceptionProcessTest());

            serialProcessor.StartProcess(ExceptionProcessTest);
            serialProcessor.StartProcess(ExceptionProcessTest1);
            serialProcessor.StartProcess(ExceptionProcessTest2);
            serialProcessor.StartProcess(ExceptionProcessTest3);

            for (int i = 0; i < 10; i++)
            {
                updateSerialProcessorDriver.Update();
                updateParallelProcessorDriver.Update();
            }

            Debug.Log($"#{Time.frameCount}: Done");
        }

        IEnumerator ExceptionProcessTest2222(IEnumerator e)
        {
            yield break;
        }

        IEnumerator ExceptionProcessTest()
        {
            string prefix = $"{nameof(ExceptionProcessTest)}";

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} enter");
            throw new Exception(prefix);

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} exit");
        }

        IEnumerator ExceptionProcessTest1()
        {
            string prefix = $"{nameof(ExceptionProcessTest1)}";
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} enter");
            try
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} try");
                throw new Exception(prefix);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} catch");
                throw;
            }

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} exit");
        }

        IEnumerator ExceptionProcessTest2()
        {
            string prefix = $"{nameof(ExceptionProcessTest2)}";
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} enter");
            yield return null;

            try
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} try");
                throw new Exception($"{prefix}: from try");
            }
            finally
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} finally");
                throw new Exception($"{prefix}: from finally");
            }

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} exit");
        }

        IEnumerator ExceptionProcessTest3()
        {
            string prefix = $"{nameof(ExceptionProcessTest3)}";
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} enter");

            yield return null;

            try
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} try");
                yield return ExceptionProcessTest2();
            }
            finally
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} finally start");
                throw new Exception($"{prefix}: from finally");

                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} finally finish");
            }

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {prefix} exit");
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