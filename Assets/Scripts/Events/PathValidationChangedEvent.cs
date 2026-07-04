using BottlePath.Model;

namespace BottlePath.Events
{
    public readonly struct PathValidationChangedEvent
    {
        public PathValidationResult Result { get; }

        public PathValidationChangedEvent(PathValidationResult result)
        {
            Result = result;
        }
    }
}
