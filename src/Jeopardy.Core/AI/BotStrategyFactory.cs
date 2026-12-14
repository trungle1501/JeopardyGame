using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.AI;

// Giao dien Factory Method cho viec khoi tao chien luoc AI Bot theo cau hinh balance_config.json
public interface IBotStrategyFactory
{
    IBotDecisionStrategy Create(BotDifficulty difficulty, BalanceSettings balance);
    void RegisterStrategy(BotDifficulty difficulty, Func<BalanceSettings, IBotDecisionStrategy> creator);
}

// Concrete Creator cua Factory Method Pattern cho AI Bot
public sealed class BotStrategyFactory : IBotStrategyFactory
{
    private readonly Dictionary<BotDifficulty, Func<BalanceSettings, IBotDecisionStrategy>> _registry;

    public BotStrategyFactory()
    {
        _registry = new Dictionary<BotDifficulty, Func<BalanceSettings, IBotDecisionStrategy>>
        {
            [BotDifficulty.Easy] = balance => new EasyBotStrategy(balance.GetBotAccuracy(BotDifficulty.Easy)),
            [BotDifficulty.Medium] = balance => new MediumBotStrategy(balance.GetBotAccuracy(BotDifficulty.Medium)),
            [BotDifficulty.Hard] = balance => new HardBotStrategy(balance.GetBotAccuracy(BotDifficulty.Hard))
        };
    }

    // Ho tro mo rong OCP: dang ky chien luoc AI moi tai Composition Root ma khong sua Engine
    public void RegisterStrategy(BotDifficulty difficulty, Func<BalanceSettings, IBotDecisionStrategy> creator)
    {
        if (creator == null) throw new ArgumentNullException(nameof(creator));
        _registry[difficulty] = creator;
    }

    public IBotDecisionStrategy Create(BotDifficulty difficulty, BalanceSettings balance)
    {
        if (balance == null) throw new ArgumentNullException(nameof(balance));
        if (_registry.TryGetValue(difficulty, out var creator))
            return creator(balance);

        throw new InvalidGameConfigException($"BotDifficulty '{difficulty}' is not registered in BotStrategyFactory.");
    }
}
