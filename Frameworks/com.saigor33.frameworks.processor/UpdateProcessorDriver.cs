using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class UpdateProcessorDriver<TProcessor> where TProcessor : BaseProcessor
    {
        readonly LinkedList<BaseProcessorWrapper<TProcessor>> _processors = new();

        public void Update()
        {
            LinkedListNode<BaseProcessorWrapper<TProcessor>> currentProcessorNode = _processors.First;

            while (currentProcessorNode != null)
            {
                LinkedListNode<BaseProcessorWrapper<TProcessor>> nextProcessorNode = currentProcessorNode.Next;

                BaseProcessorWrapper<TProcessor> processor = currentProcessorNode.Value;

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

        internal void Register(BaseProcessorWrapper<TProcessor> processor)
        {
            _processors.AddLast(processor);
        }
    }
}