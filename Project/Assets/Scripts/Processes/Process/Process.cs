using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Frameworks.Processor
{
    public class Process // todo: use internal modifier
    {
        public enum State
        {
            WaitNextMove,
            Moving,
            Finished
        }

        class UnhandledYieldReturnTypeException : Exception
        {
            public UnhandledYieldReturnTypeException(Type type) : base(
                message: "Frameworks.Processor: Unhandled yield return type"
            )
            {
                base.Data.Add(key: "TypeFullName", type.FullName);
            }
        }

        class UnsupportedIEnumerableYieldReturnTypeException : Exception
        {
            public UnsupportedIEnumerableYieldReturnTypeException() : base(
                message: "Frameworks.Processor: Unsupported IEnumerable yield return type"
            ) { }
        }

        class DisposeEnumeratorsException : Exception
        {
            public DisposeEnumeratorsException(Exception[] enumeratorFinallyInterceptedExceptions) :
                base(
                    message: "Frameworks.Processor: Dispose enumerators exception",
                    enumeratorFinallyInterceptedExceptions.Length > 1
                        ? new AggregateException(enumeratorFinallyInterceptedExceptions)
                        : enumeratorFinallyInterceptedExceptions[0]
                ) { }
        }

        class ExternalErrorHandlingException : Exception
        {
            public ExternalErrorHandlingException(Exception originalException, Exception externalException) :
                base(
                    message: "Frameworks.Processor: Dispose enumerators exception",
                    new AggregateException(originalException, externalException)
                ) { }
        }

        public State state { get; private set; } = State.WaitNextMove;

        readonly IDefaultExceptionLogger _defaultExceptionLogger;
        readonly ProcessAborter _processAborter;
        readonly CancellationToken _cancellationToken;
        readonly Action<Exception> _onException;
        readonly Stack<IEnumerator> _enumerators = new();

        public Process(IDefaultExceptionLogger defaultExceptionLogger,
            ProcessAborter processAborter,
            CancellationToken cancellationToken,
            IEnumerator enumerator,
            Action<Exception> onException = null)
        {
            _defaultExceptionLogger = defaultExceptionLogger;
            _processAborter = processAborter;
            _cancellationToken = cancellationToken;
            _onException = onException;
            _enumerators.Push(enumerator);
        }

        public void Move()
        {
            state = state switch
            {
                State.Finished => throw new Exception(message: "Frameworks.Processor: process already finished"),
                State.Moving => throw new Exception(message: "Frameworks.Processor: process already moving"),
                State.WaitNextMove => State.Moving,
                _ => state
            };

            try
            {
                MoveInternal();
            }
            catch (Exception exception)
            {
                bool isHandleDisposeEnumeratorsSuccess = HandleDisposeEnumerators(
                    out Exception[] enumeratorFinallyInterceptedExceptions
                );

                state = State.Finished;

                if (exception is not ProcessAbortException)
                {
                    exception.Data.Add(
                        key: "FullProcessStackTrace",
                        CollectCurrentEnumeratorsStackTraceWithException(exception)
                    );

                    HandleException(
                        isHandleDisposeEnumeratorsSuccess
                            ? exception
                            : new AggregateException(
                                exception,
                                new DisposeEnumeratorsException(enumeratorFinallyInterceptedExceptions)
                            )
                    );
                }
                else
                {
                    if (!isHandleDisposeEnumeratorsSuccess)
                    {
                        HandleException(new DisposeEnumeratorsException(enumeratorFinallyInterceptedExceptions));
                    }

                    UnityEngine.Debug.LogWarning($"#{UnityEngine.Time.frameCount}: Process aborted");
                }

                return;
            }

            bool allMovesExecuted = _enumerators.Count == 0;
            state = allMovesExecuted
                ? State.Finished
                : State.WaitNextMove;
        }

        void HandleException(Exception exception)
        {
            // todo: cache exception
            if (_onException == null)
            {
                _defaultExceptionLogger.Log(exception);
            }
            else
            {
                try
                {
                    _onException?.Invoke(exception);
                }
                catch (Exception externalException)
                {
                    _defaultExceptionLogger.Log(
                        new ExternalErrorHandlingException(
                            exception,
                            externalException
                        )
                    );
                }
            }
        }

        public State RequestCancel()
        {
            if (state == State.Moving)
            {
                _cancellationToken.RequestCancel();
            }
            else
            {
                bool isHandleDisposeEnumeratorsSuccess = HandleDisposeEnumerators(
                    out Exception[] enumeratorFinallyInterceptedExceptions
                );
                state = State.Finished;

                if (!isHandleDisposeEnumeratorsSuccess)
                {
                    HandleException(new DisposeEnumeratorsException(enumeratorFinallyInterceptedExceptions));
                }
            }

            return state;
        }

        bool HandleDisposeEnumerators(out Exception[] enumeratorFinallyInterceptedExceptions)
        {
            List<Exception> resultExceptions = null;

            foreach (IEnumerator enumerator in _enumerators)
            {
                try
                {
                    // Compiler generate class for iterate pattern.
                    // Generated class implement IEnumerator, IEnumerator<object> and IDisposable
                    // https://www.rsdn.org/?article/csharp/CSharp_Iterators.xml
                    ((IDisposable)enumerator).Dispose();
                }
                catch (Exception exception)
                {
                    resultExceptions ??= new List<Exception>();
                    resultExceptions.Add(exception);
                }
            }

            enumeratorFinallyInterceptedExceptions = resultExceptions?.ToArray();
            bool isDisposeSuccess = enumeratorFinallyInterceptedExceptions == null;

            return isDisposeSuccess;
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
                        case IEnumerable:
                            // IEnumerable method as yield return value is not supported.
                            // IEnumerable object implemented IEnumerator, therefore current object can be pass IEnumerator.
                            // The MoveNext() method is not working correctly for IEnumerable.
                            // "case IEnumerable" should be before "case IEnumerator".
                            throw new UnsupportedIEnumerableYieldReturnTypeException();
                        case IEnumerator enumerator:
                            _enumerators.Push(enumerator);
                            break;
                        default:
                            throw new UnhandledYieldReturnTypeException(current.GetType());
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

        string CollectCurrentEnumeratorsStackTraceWithException(Exception exception)
        {
            var stringBuilder = new StringBuilder();

            stringBuilder.AppendLine(exception.StackTrace);
            stringBuilder.AppendLine(value: "<StackTrace from exception:>");
            stringBuilder.AppendLine(CollectCurrentEnumeratorsStackTrace());

            return $"{stringBuilder}{exception}";
        }

        string CollectCurrentEnumeratorsStackTrace()
        {
            var stringBuilder = new StringBuilder();
            foreach (IEnumerator enumerator in _enumerators)
            {
                stringBuilder.AppendLine(enumerator.ToString());
            }

            stringBuilder.AppendLine(value: "<Restored StackTrace from enumerators (shown only IEnumerator methods):>");

            return $"{stringBuilder}";
        }
    }
}