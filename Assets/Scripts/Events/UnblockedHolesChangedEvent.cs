using System.Collections.Generic;

namespace BottlePath.Events
{
    public sealed class UnblockedHolesChangedEvent
    {
        // A read-only collection of slot IDs that have an open path from the entry point
        public IReadOnlyList<int> UnblockedSlotIds { get; }

        public UnblockedHolesChangedEvent(IReadOnlyList<int> unblockedSlotIds)
        {
            UnblockedSlotIds = unblockedSlotIds ?? new List<int>();
        }
    }
}