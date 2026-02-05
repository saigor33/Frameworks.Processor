using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class UpdateSerialProcessorDriver
    {
        readonly LinkedList<SerialProcessorWrapper> _processors = new();

        public void Update()
        {
            LinkedListNode<SerialProcessorWrapper> currentProcessorNode = _processors.First;

            while (currentProcessorNode != null)
            {
                LinkedListNode<SerialProcessorWrapper> nextProcessorNode = currentProcessorNode.Next;

                SerialProcessorWrapper processor = currentProcessorNode.Value;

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

        internal void Register(SerialProcessorWrapper serialProcessorWrapper)
        {
            _processors.AddLast(serialProcessorWrapper);
        }
    }
}