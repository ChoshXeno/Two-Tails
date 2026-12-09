using TwoTails.Prototype;

namespace TwoTails.Adventure
{
    public enum AdventureMode { SplitScreen, Online }
    public enum SanctuaryPhase { Night, Sunrise }

    public sealed class AdventureProgress
    {
        private readonly bool[] completed = new bool[3];
        private readonly System.Collections.Generic.HashSet<PrototypeSpecies> rescued = new();
        private readonly System.Collections.Generic.HashSet<PrototypeSpecies> available = new()
        {
            PrototypeSpecies.Fox, PrototypeSpecies.Monkey
        };

        public bool IntroCompleted { get; internal set; }
        public SanctuaryPhase Phase { get; private set; }
        public bool DemoMode { get; }
        public AdventureProgress(bool demoMode) => DemoMode = demoMode;
        public bool IsLevelComplete(int level) => level is >= 1 and <= 3 && completed[level - 1];
        public bool IsRescued(PrototypeSpecies animal) => rescued.Contains(animal);
        public bool IsAvailable(PrototypeSpecies animal) => available.Contains(animal);

        public void MarkRescued(PrototypeSpecies animal)
        {
            rescued.Add(animal);
            available.Add(animal);
        }

        public void MarkLevelComplete(int level)
        {
            if (level is < 1 or > 3) return;
            completed[level - 1] = true;
            if (level != 1) return;
            available.Add(PrototypeSpecies.Beaver);
            available.Add(PrototypeSpecies.Otter);
            Phase = SanctuaryPhase.Sunrise;
            if (!DemoMode) return;
            available.Add(PrototypeSpecies.Elephant);
            available.Add(PrototypeSpecies.Rabbit);
        }
    }
}
