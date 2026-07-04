using BottlePath.Data;
using BottlePath.Model;

namespace BottlePath.Events
{

    public readonly struct LevelLoadedEvent
    {
        public LevelData LevelData { get; }
        public LevelModel Level { get; }

        public LevelLoadedEvent(LevelData levelData, LevelModel level)
        {
            LevelData = levelData;
            Level = level;
        }
    }

    public struct LevelStartEvent
    {
        
    }
    public struct LevelFailedEvent
    {

    }

     public struct LevelCompletedEvent
    {

    }
    public struct RequestNextLevelEvent
    {
        
    }
}