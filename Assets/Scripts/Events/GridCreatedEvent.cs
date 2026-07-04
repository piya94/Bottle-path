using BottlePath.Model;
using UnityEngine;
namespace BottlePath.Events
{
    public struct GridCreatedEvent 
    {
        public GridModel Grid;
        public GridCreatedEvent(GridModel grid)
        {
            Grid = grid;
        }
    }
}

