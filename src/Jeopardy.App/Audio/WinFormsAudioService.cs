using System.Runtime.InteropServices;
using System.Text;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.App.Audio;

// Dich vu am thanh WinForms su dung Windows MCI (winmm.dll): phat nhac nen 30s lap voi delay 3s, chinh volume in-app & mute, kem 5 SFX
public sealed class WinFormsAudioService : IAudioService
{
    private const string BgmAlias = "JeopardyBgm";
    private const string SfxAlias = "JeopardySfx";

    private readonly string _audioDir;
    private readonly int _loopDelayMs;
    private readonly object _syncLock = new();

    private System.Windows.Forms.Timer? _loopMonitorTimer;
    private bool _bgmRequested;
    private bool _bgmOpened;
    private bool _inDelayGap;
    private DateTime _delayEndsAtUtc;
    private int _volumePercent;
    private bool _isMuted;
    private bool _disposed;

    public int VolumePercent => _volumePercent;
    public bool IsMuted => _isMuted;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern int mciSendString(string command, StringBuilder? returnValue, int returnLength, IntPtr winHandle);

    public WinFormsAudioService(string baseDirectory, int defaultVolumePercent = 50, int loopDelaySeconds = 3)
    {
        _audioDir = Path.Combine(baseDirectory, "assets", "audio");
        _volumePercent = Math.Clamp(defaultVolumePercent, 0, 100);
        _loopDelayMs = Math.Max(0, loopDelaySeconds) * 1000;
    }

    public void SetVolume(int volumePercent)
    {
        lock (_syncLock)
        {
            if (_disposed) return;
            _volumePercent = Math.Clamp(volumePercent, 0, 100);
            ApplyBgmVolumeUnsafe();
        }
    }

    public void SetMuted(bool muted)
    {
        lock (_syncLock)
        {
            if (_disposed) return;
            _isMuted = muted;
            ApplyBgmVolumeUnsafe();
        }
    }

    // Bat dau phat vong lap nhac nen Jeopardy (~30s) kem khoang nghi 3s giua cac lan phat (chi dung o man hinh thiet lap)
    public void StartSetupBgmLoop()
    {
        lock (_syncLock)
        {
            if (_disposed) return;
            string bgmPath = Path.Combine(_audioDir, "jeopardy_think_30s.mp3");
            if (!File.Exists(bgmPath))
                return;

            _bgmRequested = true;
            _inDelayGap = false;

            if (!_bgmOpened)
            {
                SendMci($"close {BgmAlias}");
                int openErr = SendMci($"open \"{bgmPath}\" type mpegvideo alias {BgmAlias}");
                if (openErr != 0)
                    return;
                _bgmOpened = true;
            }

            SendMci($"play {BgmAlias} from 0");
            ApplyBgmVolumeUnsafe();

            // Dung WinForms Timer (cung UI thread voi MCI alias vi MCI alias gan voi thread da mo thiet bi)
            if (_loopMonitorTimer == null)
            {
                _loopMonitorTimer = new System.Windows.Forms.Timer { Interval = 400 };
                _loopMonitorTimer.Tick += OnMonitorTick;
            }
            _loopMonitorTimer.Start();
        }
    }

    // Dung nhac nen sach se khi buoc vao ban choi hoac thoat ung dung
    public void StopBgm()
    {
        lock (_syncLock)
        {
            _bgmRequested = false;
            _inDelayGap = false;
            _loopMonitorTimer?.Stop();
            _loopMonitorTimer?.Dispose();
            _loopMonitorTimer = null;

            if (_bgmOpened)
            {
                SendMci($"stop {BgmAlias}");
                SendMci($"close {BgmAlias}");
                _bgmOpened = false;
            }
        }
    }

    // Phat cac hieu ung am thanh SFX (tuan thu muc volume va mute in-app)
    public void PlaySfx(SoundEffectType effect)
    {
        lock (_syncLock)
        {
            if (_disposed || _isMuted || _volumePercent <= 0)
                return;

            string fileName = effect switch
            {
                SoundEffectType.TileSelect => "sfx_tile_select.wav",
                SoundEffectType.AnswerCorrect => "sfx_correct.wav",
                SoundEffectType.AnswerWrong => "sfx_wrong.wav",
                SoundEffectType.DeathAlarm => "sfx_death_alarm.wav",
                SoundEffectType.PodiumFanfare => "sfx_podium_fanfare.wav",
                _ => "sfx_tile_select.wav"
            };

            string path = Path.Combine(_audioDir, fileName);
            if (!File.Exists(path))
                return;

            SendMci($"close {SfxAlias}");
            if (SendMci($"open \"{path}\" type mpegvideo alias {SfxAlias}") == 0)
            {
                int mciVol = _volumePercent * 10;
                SendMci($"setaudio {SfxAlias} volume to {mciVol}");
                SendMci($"play {SfxAlias} from 0");
            }
        }
    }

    private void OnMonitorTick(object? sender, EventArgs e)
    {
        lock (_syncLock)
        {
            if (_disposed || !_bgmRequested || !_bgmOpened)
                return;

            if (_inDelayGap)
            {
                if (DateTime.UtcNow >= _delayEndsAtUtc)
                {
                    _inDelayGap = false;
                    SendMci($"play {BgmAlias} from 0");
                    ApplyBgmVolumeUnsafe();
                }
                return;
            }

            string mode = QueryMci($"status {BgmAlias} mode");
            if (string.Equals(mode, "stopped", StringComparison.OrdinalIgnoreCase))
            {
                _inDelayGap = true;
                _delayEndsAtUtc = DateTime.UtcNow.AddMilliseconds(_loopDelayMs);
            }
        }
    }

    private void ApplyBgmVolumeUnsafe()
    {
        if (!_bgmOpened) return;
        int mciVolume = _isMuted ? 0 : _volumePercent * 10; // Thang MCI: 0..1000
        SendMci($"setaudio {BgmAlias} volume to {mciVolume}");
    }

    private static int SendMci(string command)
    {
        return mciSendString(command, null, 0, IntPtr.Zero);
    }

    private static string QueryMci(string command)
    {
        var sb = new StringBuilder(128);
        int err = mciSendString(command, sb, sb.Capacity, IntPtr.Zero);
        return err == 0 ? sb.ToString().Trim() : string.Empty;
    }

    public void Dispose()
    {
        lock (_syncLock)
        {
            if (_disposed) return;
            _disposed = true;
            _bgmRequested = false;
            _loopMonitorTimer?.Stop();
            _loopMonitorTimer?.Dispose();
            _loopMonitorTimer = null;
            SendMci($"stop {BgmAlias}");
            SendMci($"close {BgmAlias}");
            SendMci($"stop {SfxAlias}");
            SendMci($"close {SfxAlias}");
            _bgmOpened = false;
        }
    }
}
