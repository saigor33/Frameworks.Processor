using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Frameworks.Processor
{
    public class Test : MonoBehaviour
    {
        [ContextMenu(itemName: "ExecuteTest")]
        void ExecuteTest()
        {
            // IEnumerator enumerator = Process1Wrapper();
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(ExecuteTest)} created");
            //
            // enumerator.MoveNext();
            //
            // var enumeratorCurrent = (IEnumerator)enumerator.Current;
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(ExecuteTest)} MoveNext 1 ({enumeratorCurrent})");
            // enumeratorCurrent.MoveNext();
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(ExecuteTest)} MoveNext 2");
            // enumeratorCurrent.MoveNext();
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(ExecuteTest)} MoveNext 3");
            // enumerator.MoveNext();
            // UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(ExecuteTest)} MoveNext 4");

            // ((IDisposable)enumerator).Dispose();

            var process = new Process(Process1Wrapper());

            // когда должно выполнится:
            // стандартное завершение
            // краш во вложенном методе
            while (process.state != Processor.Process.State.Finished)
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(ExecuteTest)} Move");
                process.Move();
            }

            // утечка:
            // Если IEnumerator отменили, но там уже был начат процесс, а в finally освобождение ресурсов

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: Done");
        }

        IEnumerator Process1Wrapper()
        {
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1Wrapper)} enter");

            try
            {
                yield return Process1();

                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1Wrapper)} try finished");
            }
            finally
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1Wrapper)} finally");
            }

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1Wrapper)} exit");
        }

        IEnumerator Process1()
        {
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} enter");

            try
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 1 try");
            }

            // catch (Exception e)
            // {
            //     UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 1 catch");
            // }
            finally
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 1 finally");
            }

            yield return null;

            try
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 2 try");
                throw new Exception(message: "test");
            }

            // catch (Exception e)
            // {
            //     UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 2 catch");
            // }
            finally
            {
                UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} 2 finally");
            }

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process1)} exit");
        }

        public IEnumerator GetEnumerator()
        {
            return Process();
        }

        IEnumerator<IEnumerator> Process()
        {
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process)} start");
            yield return null;

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process)} 1");

            yield return Process();

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process)} 2");

            yield return Process2();

            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}: {nameof(Process)} finished");
        }

        IEnumerator Process2()
        {
            yield return 1;
        }
    }
}