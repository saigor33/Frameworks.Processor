using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Frameworks.Processor
{
    public class Process // todo: use internal modifier
    {
        public ProcessState state { get; private set; } = ProcessState.WaitNextMove;

        public bool isFailed =>
            state != ProcessState.Finished
                ? throw new Exception(message: "Frameworks.Processor: Process is busy")
                : _exception != null;

        public Exception exception =>
            !isFailed
                ? throw new Exception(message: "Frameworks.Processor: Process is not failed")
                : _exception;

        readonly IDefaultExceptionLogger _defaultExceptionLogger;
        readonly ProcessAborter _processAborter;
        readonly CancellationToken _cancellationToken;
        readonly Action<Exception> _onException;
        readonly Stack<IEnumerator> _enumerators = new();
        Exception _exception;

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
                ProcessState.Finished => throw new Exception(message: "Frameworks.Processor: process already finished"),
                ProcessState.Finishing => throw new Exception(message: "Frameworks.Processor: process is finishing"),
                ProcessState.Moving => throw new Exception(message: "Frameworks.Processor: process already moving"),
                ProcessState.WaitNextMove => ProcessState.Moving,
                _ => state
            };

            try
            {
                MoveInternal();
            }
            catch (Exception exception)
            {
                state = ProcessState.Finishing;

                Exception resultException = HandleInterruption(exception);
                _exception = resultException;
                state = ProcessState.Finished;

                if (resultException != null)
                {
                    DispatchException(resultException);
                }

                return;
            }

            bool allMovesExecuted = _enumerators.Count == 0;
            if (allMovesExecuted)
            {
                state = ProcessState.Finished;
            }
            else if (_cancellationToken.isCancelRequested)
            {
                Cancel();
            }
            else
            {
                state = ProcessState.WaitNextMove;
            }
        }

        internal ProcessState RequestCancel()
        {
            if (state == ProcessState.Finished || state == ProcessState.Finishing)
            {
                return state;
            }

            if (state == ProcessState.Moving)
            {
                _cancellationToken.RequestCancel();
            }
            else
            {
                Cancel();
            }

            return state;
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

        Exception HandleInterruption(Exception exception)
        {
            bool isDisposeSuccess = HandleDisposeEnumerators(
                out DisposeEnumeratorsException disposeEnumeratorsException
            );

            if (exception is ProcessAborter.ProcessAbortException)
            {
                return disposeEnumeratorsException;
            }

            string fullProcessStackTrace = CollectCurrentEnumeratorsStackTraceWithException(exception);
            exception.Data.Add(key: "FullProcessStackTrace", fullProcessStackTrace);

            return !isDisposeSuccess
                ? new AggregateException(
                    exception,
                    disposeEnumeratorsException
                )
                : exception;
        }

        void Cancel()
        {
            state = ProcessState.Finishing;

            bool isHandleDisposeEnumeratorsSuccess = HandleDisposeEnumerators(
                out DisposeEnumeratorsException disposeEnumeratorsException
            );
            _exception = disposeEnumeratorsException;
            state = ProcessState.Finished;

            if (!isHandleDisposeEnumeratorsSuccess)
            {
                DispatchException(disposeEnumeratorsException);
            }
        }

        bool HandleDisposeEnumerators(out DisposeEnumeratorsException disposeEnumeratorsException)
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

            disposeEnumeratorsException = resultExceptions != null
                ? new DisposeEnumeratorsException(resultExceptions.ToArray())
                : null;
            bool isDisposeSuccess = disposeEnumeratorsException == null;

            return isDisposeSuccess;
        }

        void DispatchException(Exception exception)
        {
            if (_onException == null)
            {
                WriteToDefaultLogger(exception);
            }
            else
            {
                try
                {
                    _onException.Invoke(exception);
                }
                catch (Exception externalException)
                {
                    WriteToDefaultLogger(
                        new ExternalErrorHandlingException(
                            exception,
                            externalException
                        )
                    );
                }
            }
        }

        void WriteToDefaultLogger(Exception exception)
        {
            try
            {
                _defaultExceptionLogger.Log(exception);
            }
            catch
            {
                // Last line of defense: logging must never break process state or the scheduler.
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