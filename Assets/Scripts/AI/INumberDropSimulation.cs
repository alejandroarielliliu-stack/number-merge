using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Headless contract shared by training, evaluation and automated tests.
    /// A successful PlayColumn call resolves the complete logical turn synchronously.
    /// </summary>
    public interface INumberDropSimulation
    {
        void Reset(ulong seed);
        NumberDropSimulationState GetState();
        bool CanDrop(int column);
        TurnResult PlayColumn(int column);
        bool IsGameOver { get; }
    }
}
