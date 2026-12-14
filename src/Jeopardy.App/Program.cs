using System.Windows.Forms;
using Jeopardy.App.Audio;
using Jeopardy.App.Controllers;
using Jeopardy.App.Forms;
using Jeopardy.App.Theme;
using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;
using Jeopardy.Data.Repositories;
using Jeopardy.Data.Services;

namespace Jeopardy.App;

// Composition Root: diem lap rap duy nhat cho Constructor Injection (DIP/DI) - doi luu tru/AI/am thanh khong sua Core
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Bat ngoai le toan cuc de game khong bao gio crash tho bao truoc nguoi dung
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) =>
        {
            MessageBox.Show(
                $"An unexpected error occurred:\n{args.Exception.Message}\n\nThe game recovered safely.",
                "Jeopardy Recovery",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        };

        string baseDir = ResolveProjectBaseDirectory();
        AuroraTheme.InitializeFonts(baseDir);

        try
        {
            // Lap rap cac phu thuoc qua Interface (Dependency Inversion Principle)
            string configPath = Path.Combine(baseDir, "data", "balance_config.json");
            string questionsDir = Path.Combine(baseDir, "data", "questions");
            string savesDir = Path.Combine(baseDir, "data", "saves");
            string highScorePath = Path.Combine(savesDir, "highscores.json");

            IBalanceConfigLoader balanceLoader = new JsonBalanceConfigLoader(configPath);
            BalanceSettings initialBalance = balanceLoader.LoadBalanceSettings();

            IQuestionBankLoader bankLoader = new JsonQuestionBankLoader(questionsDir);
            ISaveStorage saveStorage = new JsonSaveStorage(savesDir, initialBalance.MaxSaveSlots);
            IHighScoreRepository highScoreRepo = new JsonHighScoreRepository(highScorePath, initialBalance.MaxHighScores);
            IRandomProvider randomProvider = new SystemRandomProvider();
            ITileEffectFactory tileEffectFactory = new TileEffectFactory();
            IBotStrategyFactory botStrategyFactory = new BotStrategyFactory();
            IAudioService audioService = new WinFormsAudioService(baseDir, initialBalance.DefaultAudioVolume, initialBalance.BgmLoopDelaySeconds);

            using var controller = new GameController(
                bankLoader,
                balanceLoader,
                saveStorage,
                highScoreRepo,
                randomProvider,
                tileEffectFactory,
                botStrategyFactory,
                audioService);

            // Xac thuc kho cau hoi truoc khi mo giao dien chinh
            controller.GetQuestionBank();

            Application.Run(new FrmStartSetup(controller));
        }
        catch (JeopardyException ex)
        {
            MessageBox.Show(
                $"Failed to start Jeopardy:\n{ex.Message}",
                "Configuration Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            AuroraTheme.DisposeResources();
        }
    }

    // Giai quyet thu muc goc bang duong dan tuong doi (ho tro ca chay tu bin/Debug lan thu muc publish Clean-room)
    private static string ResolveProjectBaseDirectory()
    {
        string current = AppContext.BaseDirectory;
        if (Directory.Exists(Path.Combine(current, "data", "questions")))
            return current;

        DirectoryInfo? dir = new DirectoryInfo(current);
        for (int i = 0; i < 6 && dir != null; i++)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "data", "questions")))
                return dir.FullName;
            dir = dir.Parent;
        }

        return current;
    }
}
