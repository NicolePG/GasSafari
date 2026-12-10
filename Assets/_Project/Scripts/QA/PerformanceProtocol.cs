#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Globalization;
using GasSafari.Progression;
using GasSafari.Save;
using UnityEngine;

namespace GasSafari.QA
{
    // Protocolo único de M9-03 (docs/14): calidad por defecto del juego entregado, pantalla completa visible a 1920 × 1080,
    // VSync y límite de FPS desactivados. Los argumentos -perf-* solo existen para aislar causas en pasadas de diagnóstico.
    public sealed class PerformanceProtocol
    {
        public const string Activate = "-perf";
        public string OutputDir { get; private set; }
        public string[] Scenes { get; private set; } = Array.Empty<string>();
        public string Quality { get; private set; }
        public FullScreenMode Window { get; private set; } = FullScreenMode.FullScreenWindow;
        public int VSync { get; private set; }
        // PV-86: -perf-boss lleva la balsa a la marca del pulpo o del dragón antes de medir (jefe en pantalla).
        public bool Boss { get; private set; }

        public static bool Requested(string[] args) => Array.IndexOf(args, Activate) >= 0;

        public static PerformanceProtocol Parse(string[] args)
        {
            var protocol = new PerformanceProtocol
            {
                Quality = QualitySettings.names[GameSettings.QualityLevelFor(new SaveData.SettingsRecord().quality)]
            };
            protocol.Boss = Array.IndexOf(args, "-perf-boss") >= 0;
            for (int i = 0; i < args.Length - 1; i++)
            {
                string value = args[i + 1];
                switch (args[i])
                {
                    case "-perf-out": protocol.OutputDir = value; break;
                    case "-perf-scenes": protocol.Scenes = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); break;
                    case "-perf-quality": protocol.Quality = value; break;
                    case "-perf-vsync": protocol.VSync = int.Parse(value, CultureInfo.InvariantCulture); break;
                    case "-perf-window":
                        protocol.Window = value == "windowed" ? FullScreenMode.Windowed
                            : value == "exclusive" ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
                        break;
                }
            }
            return protocol;
        }

        public void Apply()
        {
#if !UNITY_EDITOR
            Screen.SetResolution(1920, 1080, Window);
#endif
            int level = Array.IndexOf(QualitySettings.names, Quality);
            if (level >= 0)
                QualitySettings.SetQualityLevel(level, true);
            // SetQualityLevel repone el VSync del nivel (Medium en adelante lo activa).
            QualitySettings.vSyncCount = VSync;
            Application.targetFrameRate = -1;
        }

        // PV-60 se midió con el portátil a batería y casi descargado: el protocolo exige corriente y lo deja registrado.
        public string Describe() => string.Format(CultureInfo.InvariantCulture,
            "Quality {0} | VSync {1} | targetFrameRate {2} | {3} | {4}x{5} @ {6} Hz | Battery {7} {8:P0}",
            QualitySettings.names[QualitySettings.GetQualityLevel()], QualitySettings.vSyncCount, Application.targetFrameRate,
            Screen.fullScreenMode, Screen.width, Screen.height, Screen.currentResolution.refreshRateRatio.value.ToString("F2", CultureInfo.InvariantCulture),
            SystemInfo.batteryStatus, SystemInfo.batteryLevel);
    }
}
#endif
