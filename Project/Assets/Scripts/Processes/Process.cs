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

        public State state => _state;

        readonly Stack<IEnumerator> _enumerators = new();
        State _state = State.WaitStart;

        public Process(IEnumerator enumerator)
        {
            _enumerators.Push(enumerator);
        }

        public void Move()
        {
            if (_state == State.Finished)
            {
                throw new Exception(message: "Frameworks.Processor: process already finished");
            }

            if (_state == State.WaitStart)
            {
                _state = State.InProgress;
            }

            MoveInternal();

            if (_enumerators.Count == 0)
            {
                _state = State.Finished;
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