using VContainer;
using VContainer.Unity;

public class GameLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<GameState>(Lifetime.Singleton);
        builder.Register<BoardService>(Lifetime.Singleton);

        builder.RegisterComponentInHierarchy<GridGenerator>();
        builder.RegisterComponentInHierarchy<CrystalSpawner>();
    }
}