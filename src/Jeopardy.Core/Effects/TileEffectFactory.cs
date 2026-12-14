using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Effects;

// Giao dien Factory Method Pattern cho viec khoi tao ITileEffect (Creational GoF Pattern)
public interface ITileEffectFactory
{
    ITileEffect Create(TileEffectType effectType);
    void RegisterEffect(TileEffectType effectType, Func<ITileEffect> creator);
}

// Concrete Creator cua Factory Method Pattern: dang ky va khoi tao cac hieu ung o khong can sua Core (OCP)
public sealed class TileEffectFactory : ITileEffectFactory
{
    private readonly Dictionary<TileEffectType, Func<ITileEffect>> _registry;

    public TileEffectFactory()
    {
        _registry = new Dictionary<TileEffectType, Func<ITileEffect>>
        {
            [TileEffectType.Standard] = () => new StandardScoreEffect(),
            [TileEffectType.DoubleScore] = () => new DoubleScoreEffect(),
            [TileEffectType.HalveScore] = () => new HalveScoreEffect(),
            [TileEffectType.LoseTurn] = () => new LoseTurnEffect(),
            [TileEffectType.BonusOrPenalty] = () => new BonusOrPenaltyEffect(),
            [TileEffectType.DeathQuestion] = () => new DeathQuestionEffect()
        };
    }

    // Cho phep mo rong (OCP) bang cach dang ky Concrete ITileEffect moi tai Composition Root
    public void RegisterEffect(TileEffectType effectType, Func<ITileEffect> creator)
    {
        if (creator == null) throw new ArgumentNullException(nameof(creator));
        _registry[effectType] = creator;
    }

    // Tao doi tuong ITileEffect tuong ung voi loai hieu ung
    public ITileEffect Create(TileEffectType effectType)
    {
        if (_registry.TryGetValue(effectType, out var creator))
            return creator();

        throw new InvalidGameConfigException($"TileEffectType '{effectType}' is not registered in TileEffectFactory.");
    }
}
