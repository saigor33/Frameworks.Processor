using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class Process
    {
        public enum State
        {
            WaitStart,
            InProgress,
            Finished
        }

        class UnhandledTypeException : Exception
        {
            public UnhandledTypeException(Type type) : base(message: "Frameworks.Processor: Unhandled type")
            {
                base.Data.Add(key: "TypeFullName", type.FullName);
            }
        }

        public State state { get; private set; } = State.WaitStart;

        readonly IDefaultExceptionLogger _defaultExceptionLogger;
        readonly Action<Exception> _onException;
        readonly Stack<IEnumerator> _enumerators = new();

        public Process(IEnumerator enumerator,
            IDefaultExceptionLogger defaultExceptionLogger,
            Action<Exception> onException = null)
        {
            _defaultExceptionLogger = defaultExceptionLogger;
            _onException = onException;
            _enumerators.Push(enumerator);
        }

        public void Move()
        {
            if (state == State.Finished)
            {
                throw new Exception(message: "Frameworks.Processor: process already finished");
            }

            if (state == State.WaitStart)
            {
                state = State.InProgress;
            }

            try
            {
                MoveInternal();
            }
            catch (Exception e)
            {
                foreach (IEnumerator enumerator in _enumerators)
                {
                    // Compiler generate class for iterate pattern.
                    // Generated class implement IEnumerator, IEnumerator<object> and IDisposable
                    // https://www.rsdn.org/?article/csharp/CSharp_Iterators.xml
                    ((IDisposable)enumerator).Dispose();
                }

                // todo: cache exception
                if (_onException == null)
                {
                    _defaultExceptionLogger.Log(e);
                }
                else
                {
                    _onException?.Invoke(e);
                }

                state = State.Finished;
                return;
            }

            if (_enumerators.Count == 0)
            {
                state = State.Finished;
            }
        }

        void MoveInternal()
        {
            while (true)
            {
                IEnumerator currentEnumerator = _enumerators.Peek();
                bool isFinished = !currentEnumerator.MoveNext();
                if (!isFinished)
                {
                    object current = currentEnumerator.Current;
                    switch (current)
                    {
                        case null:
                            return;
                        case IEnumerator enumerator:
                            _enumerators.Push(enumerator);
                            break;
                        default:
                            throw new UnhandledTypeException(current.GetType());
                    }
                }
                else
                {
                    _enumerators.Pop();
                    if (_enumerators.Count == 0)
                    {
                        return;
                    }
                }
            }
        }
    }
}