using System.Collections.Generic;
using BottlePath.Model;

namespace BottlePath.Events
{
    public readonly struct BottleHolderSlotsChangedEvent
    {
        public IReadOnlyList<BottleHolderSlot> Slots { get; }

        public BottleHolderSlotsChangedEvent(IReadOnlyList<BottleHolderSlot> slots)
        {
            Slots = slots;
        }
    }
}
