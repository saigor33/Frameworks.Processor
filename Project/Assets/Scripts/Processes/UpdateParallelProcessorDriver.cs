using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class UpdateParallelProcessorDriver
    {
        readonly LinkedList<ParallelProcessorWrapper> _processors = new();

        public void Update()
        {
            LinkedListNode<ParallelProcessorWrapper> currentProcessorNode = _processors.First;

            while (currentProcessorNode != null)
            {
                LinkedListNode<ParallelProcessorWrapper> nextProcessorNode = currentProcessorNode.Next;

                ParallelProcessorWrapper processor = currentProcessorNode.Value;

                if (processor.isDeinitialized)
                {
                    _processors.Remove(currentProcessorNode);
                }
                else
                {
                    processor.Update();
                }

                currentProcessorNode = nextProcessorNode;
            }
        }

        internal void Register(ParallelProcessorWrapper processor)
        {
            _processors.AddLast(processor);
        }
    }
}