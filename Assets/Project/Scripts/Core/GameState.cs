using System;
using R3;

public enum GamePhase { Playing, Won, Lost }

public class GameState : IDisposable
{
    public ReactiveProperty<GamePhase> Phase { get; } = new(GamePhase.Playing);
    public ReactiveProperty<int> Score { get; } = new(0);
    public ReactiveProperty<int> PlacedCount { get; } = new(0);
    public Subject<CrystalItem> CrystalPlaced { get; } = new();
    public Subject<CrystalItem> CrystalMissed { get; } = new();

    public bool IsPlaying => Phase.Value == GamePhase.Playing;

    public void Dispose()
    {
        Phase.Dispose();
        Score.Dispose();
        PlacedCount.Dispose();
        CrystalPlaced.Dispose();
        CrystalMissed.Dispose();
    }
}